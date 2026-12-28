namespace Kyuto.Core.Discord

open System
open Kyuto.Core.Domain

/// What the listener lets Discord show. With everything off only the name of the app appears
/// ("Listening to Kyuto"), so turning the switches off never leaves a half-empty card.
type PresenceOptions = {
    ShowTitle: bool
    ShowArtist: bool
    /// The album, shown when the mouse is over the cover.
    ShowAlbum: bool
    ShowCover: bool
    /// The elapsed / remaining time bar.
    ShowProgress: bool
    /// A "Listen on YouTube Music" button under the card (other people see it, not the listener).
    ShowButton: bool
    /// Keep the card while paused (without the time bar). Off: the card disappears.
    KeepWhenPaused: bool
}

/// What the player is doing right now. Link is "" when there is nothing to open (a direct file or link).
type PresenceInput = {
    Track: Track
    Link: string
    ButtonLabel: string
    Playing: bool
    Position: float
    Now: int64
}

/// One Rich Presence activity, already cut to what Discord accepts. "" and 0 mean "not shown".
type PresenceActivity = {
    Details: string
    State: string
    LargeImage: string
    LargeText: string
    StartedAt: int64
    EndsAt: int64
    ButtonLabel: string
    ButtonUrl: string
}

module Presence =
    let defaults: PresenceOptions =
        { ShowTitle = true; ShowArtist = true; ShowAlbum = true; ShowCover = true; ShowProgress = true; ShowButton = true; KeepWhenPaused = false }

    /// The options with one part changed, or ValueNone when no part has that name.
    let withPart (name: string) (on: bool) (options: PresenceOptions) : PresenceOptions voption =
        match name with
        | "title" -> ValueSome { options with ShowTitle = on }
        | "artist" -> ValueSome { options with ShowArtist = on }
        | "album" -> ValueSome { options with ShowAlbum = on }
        | "cover" -> ValueSome { options with ShowCover = on }
        | "progress" -> ValueSome { options with ShowProgress = on }
        | "button" -> ValueSome { options with ShowButton = on }
        | "paused" -> ValueSome { options with KeepWhenPaused = on }
        | _ -> ValueNone

    /// The track with the length the player knows. A link or a file (direct) has no title worth showing: it would be
    /// the address or the path.
    let shown (direct: bool) (duration: float) (track: Track) : Track =
        if direct then
            { track with Title = ""; Artist = ""; Artists = [||]; Album = ""; ArtUrl = ""; DurationSeconds = duration }
        else
            { track with DurationSeconds = duration }

    /// The key of the app's own picture, uploaded under Rich Presence > Art Assets in the Discord developer portal.
    /// Used when the cover is off or the track has none.
    [<Literal>]
    let FallbackImage = "kyuto"

    let private maxText = 128
    let private maxImageUrl = 256
    let private maxButtonLabel = 32

    /// Two clock readings of the same playback may differ by this much (position sampling) and still be one card.
    let private tolerance = 2L

    let private clean (text: string) = (Option.ofObj text |> Option.defaultValue "").Trim()

    let private cut (limit: int) (text: string) =
        if text.Length <= limit then
            text
        else
            // Never split a surrogate pair (an emoji in a title).
            let stop = if Char.IsHighSurrogate(text[limit - 2]) then limit - 2 else limit - 1
            text.Substring(0, stop) + "\u2026"

    /// A text as Discord takes it: at most 128 characters, and never a single one (it rejects the whole card).
    let fit (text: string) =
        let text = clean text |> cut maxText

        if text.Length = 1 then text + "\u3164" else text

    let private artistOf (track: Track) =
        match clean track.Artist with
        | "" ->
            (Option.ofObj track.Artists |> Option.defaultValue [||])
            |> Array.filter (String.IsNullOrWhiteSpace >> not)
            |> String.concat ", "
        | artist -> artist

    let private usableImage (url: string) =
        let url = clean url
        url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && url.Length <= maxImageUrl

    /// The card for what is playing, or ValueNone when nothing should be shown (paused with "keep while paused" off).
    let build (options: PresenceOptions) (input: PresenceInput) : PresenceActivity voption =
        if not input.Playing && not options.KeepWhenPaused then
            ValueNone
        else
            let track = input.Track
            let title = if options.ShowTitle then fit track.Title else ""
            let artist = if options.ShowArtist then fit (artistOf track) else ""
            let album = if options.ShowAlbum then fit track.Album else ""
            let cover = if options.ShowCover && usableImage track.ArtUrl then clean track.ArtUrl else FallbackImage
            let timed = options.ShowProgress && input.Playing && track.DurationSeconds > 0.0

            let started, ends =
                if timed then
                    let position = Math.Clamp(input.Position, 0.0, track.DurationSeconds)
                    let start = input.Now - int64 (Math.Round position)
                    start, start + int64 (Math.Round track.DurationSeconds)
                else
                    0L, 0L

            let linked = options.ShowButton && (clean input.Link).StartsWith("https://", StringComparison.OrdinalIgnoreCase)

            ValueSome {
                Details = title
                State = artist
                LargeImage = cover
                LargeText = album
                StartedAt = started
                EndsAt = ends
                ButtonLabel = if linked then cut maxButtonLabel (fit input.ButtonLabel) else ""
                ButtonUrl = if linked then clean input.Link else ""
            }

    /// Whether Discord would show the same thing for both. A start or an end that moved a second or two is only the
    /// position being sampled, not a seek, and is not worth another update (Discord limits how often a card changes).
    let similar (a: PresenceActivity) (b: PresenceActivity) =
        let close (x: int64) (y: int64) =
            if x = 0L || y = 0L then x = y else abs (x - y) <= tolerance

        a.Details = b.Details
        && a.State = b.State
        && a.LargeImage = b.LargeImage
        && a.LargeText = b.LargeText
        && a.ButtonLabel = b.ButtonLabel
        && a.ButtonUrl = b.ButtonUrl
        && close a.StartedAt b.StartedAt
        && close a.EndsAt b.EndsAt
