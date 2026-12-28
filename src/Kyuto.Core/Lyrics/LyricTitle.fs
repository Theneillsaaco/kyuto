namespace Kyuto.Core.Lyrics

open System
open Kyuto.Core.Domain
open System.Text.RegularExpressions

/// A track as lyrics sites know it.
module LyricTitle =
    let private credit =
        Regex(@"\s*[\(\[]\s*(?:feat\.?|ft\.?|featuring)\s[^\)\]]*[\)\]]", RegexOptions.IgnoreCase ||| RegexOptions.Compiled)

    /// The title without what YouTube Music adds to it: the translation or version after " - " and a
    /// "(feat. ...)" credit.
    let shorten (title: string) : string =
        let text = if isNull title then "" else title
        let index = text.IndexOf(" - ", StringComparison.Ordinal)
        let cut = if index < 0 then text else text.Substring(0, index)
        credit.Replace(cut, "").Trim()

    /// The main artist: the first of the list, or the whole credit when there is no list.
    let mainArtist (track: Track) : string =
        match Option.ofObj track.Artists with
        | Some artists when artists.Length > 0 -> artists[0].Trim()
        | _ -> (Option.ofObj track.Artist |> Option.defaultValue "").Trim()
