module PresenceTests

open Kyuto.Core.Discord
open Kyuto.Core.Domain
open Xunit

let song: Track =
    { Id = "abc"; Title = "Song"; Artist = "Artist"; Artists = [| "Artist" |]; Album = "Album"
      DurationSeconds = 200.0; ArtUrl = "https://img.example/cover.jpg"; Kind = Song }

let input: PresenceInput =
    { Track = song; Link = "https://music.youtube.com/watch?v=abc"; ButtonLabel = "Listen on YouTube Music"
      Playing = true; Position = 50.0; Now = 1000L }

let all = Presence.defaults

let nothing: PresenceOptions =
    { ShowTitle = false; ShowArtist = false; ShowAlbum = false; ShowCover = false
      ShowProgress = false; ShowButton = false; KeepWhenPaused = false }

let built options i = (Presence.build options i).Value

[<Fact>]
let ``everything on shows the whole card`` () =
    let card = built all input
    Assert.Equal("Song", card.Details)
    Assert.Equal("Artist", card.State)
    Assert.Equal("Album", card.LargeText)
    Assert.Equal("https://img.example/cover.jpg", card.LargeImage)
    Assert.Equal(950L, card.StartedAt)
    Assert.Equal(1150L, card.EndsAt)
    Assert.Equal("https://music.youtube.com/watch?v=abc", card.ButtonUrl)
    Assert.Equal("Listen on YouTube Music", card.ButtonLabel)

[<Fact>]
let ``everything off leaves only the app image`` () =
    let card = built nothing input
    Assert.Equal("", card.Details)
    Assert.Equal("", card.State)
    Assert.Equal("", card.LargeText)
    Assert.Equal(Presence.FallbackImage, card.LargeImage)
    Assert.Equal(0L, card.StartedAt)
    Assert.Equal(0L, card.EndsAt)
    Assert.Equal("", card.ButtonUrl)

[<Fact>]
let ``each switch hides only its own part`` () =
    Assert.Equal("", (built { all with ShowTitle = false } input).Details)
    Assert.Equal("Artist", (built { all with ShowTitle = false } input).State)
    Assert.Equal("", (built { all with ShowArtist = false } input).State)
    Assert.Equal("", (built { all with ShowAlbum = false } input).LargeText)
    Assert.Equal(Presence.FallbackImage, (built { all with ShowCover = false } input).LargeImage)
    Assert.Equal(0L, (built { all with ShowProgress = false } input).StartedAt)
    Assert.Equal("", (built { all with ShowButton = false } input).ButtonUrl)

[<Fact>]
let ``paused hides the card unless asked to keep it`` () =
    let paused = { input with Playing = false }
    Assert.True((Presence.build all paused).IsNone)

    let card = built { all with KeepWhenPaused = true } paused
    Assert.Equal("Song", card.Details)
    Assert.Equal(0L, card.StartedAt) // a time bar would keep counting while paused
    Assert.Equal(0L, card.EndsAt)

[<Fact>]
let ``a position past the end stays inside the track`` () =
    let card = built all { input with Position = 999.0 }
    Assert.Equal(card.EndsAt, card.StartedAt + 200L)
    Assert.Equal(1000L, card.StartedAt + 200L)

[<Fact>]
let ``a track without duration has no time bar`` () =
    let card = built all { input with Track = { song with DurationSeconds = 0.0 } }
    Assert.Equal(0L, card.StartedAt)
    Assert.Equal(0L, card.EndsAt)

[<Fact>]
let ``a cover that is not https or too long falls back to the app image`` () =
    let http = built all { input with Track = { song with ArtUrl = "http://img.example/c.jpg" } }
    Assert.Equal(Presence.FallbackImage, http.LargeImage)

    let long = built all { input with Track = { song with ArtUrl = "https://img.example/" + String.replicate 300 "a" } }
    Assert.Equal(Presence.FallbackImage, long.LargeImage)

    let none = built all { input with Track = { song with ArtUrl = "" } }
    Assert.Equal(Presence.FallbackImage, none.LargeImage)

[<Fact>]
let ``no link means no button`` () =
    Assert.Equal("", (built all { input with Link = "" }).ButtonUrl)
    Assert.Equal("", (built all { input with Link = "/home/me/song.mp3" }).ButtonUrl)

[<Fact>]
let ``texts follow what Discord accepts`` () =
    Assert.Equal("", Presence.fit "   ")
    Assert.Equal("", Presence.fit null)
    Assert.Equal("a\u3164", Presence.fit "a") // a single character is rejected by Discord
    Assert.Equal("ab", Presence.fit " ab ")

    let long = Presence.fit (String.replicate 200 "x")
    Assert.Equal(128, long.Length)
    Assert.EndsWith("\u2026", long)

[<Fact>]
let ``a long text is never cut inside an emoji`` () =
    // 127 letters, then an emoji (two UTF-16 units) that would straddle the limit.
    let text = String.replicate 126 "x" + "\U0001F600" + "tail"
    let cut = Presence.fit text
    Assert.True(cut.Length <= 128)
    Assert.False(System.Char.IsHighSurrogate(cut[cut.Length - 2]))

[<Fact>]
let ``the artists list is used when the artist text is empty`` () =
    let card = built all { input with Track = { song with Artist = ""; Artists = [| "A"; "B" |] } }
    Assert.Equal("A, B", card.State)

[<Fact>]
let ``a small drift of the start is the same card`` () =
    let a = built all input
    let b = built all { input with Position = 51.5 } // the next poll, a second and a half later in the track
    let jumped = built all { input with Position = 120.0 }
    Assert.True(Presence.similar a b)
    Assert.False(Presence.similar a jumped)

[<Fact>]
let ``another song or another text is not the same card`` () =
    let a = built all input
    let other = built all { input with Track = { song with Title = "Other" } }
    Assert.False(Presence.similar a other)

    let timeless = built { all with ShowProgress = false } input
    Assert.False(Presence.similar a timeless)

[<Fact>]
let ``changing a part changes only that part`` () =
    Assert.Equal(ValueSome { Presence.defaults with ShowAlbum = false }, Presence.withPart "album" false Presence.defaults)
    Assert.Equal(ValueNone, Presence.withPart "nonsense" false Presence.defaults)

[<Fact>]
let ``a link or a file never shows its address`` () =
    let shown = Presence.shown true 60.0 { song with Id = "/home/me/a.mp3"; Title = "/home/me/a.mp3" }
    Assert.Equal("", shown.Title)
    Assert.Equal(60.0, shown.DurationSeconds)
