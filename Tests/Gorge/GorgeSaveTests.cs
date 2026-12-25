using System.Text.Json;
using System.Text.RegularExpressions;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public sealed class GorgeSaveTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "gorge-" + Guid.NewGuid().ToString("N")); private string File_ => Path.Combine(_folder, "farm.json");
    private GorgeSave Save() => new(File_, s => JsonSerializer.Serialize(s, Json), t => JsonSerializer.Deserialize<GorgeState>(t, Json)!);
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

    [Fact]
    public void A_farm_comes_back_from_the_disk()
    {
        var save = Save(); Assert.Equal(GorgeSave.From.Nothing, save.Load(out _)); var s = GorgeGame.Fresh(9); s.coins = 77; save.Store(s); Assert.Equal(GorgeSave.From.File, save.Load(out var back)); Assert.Equal(77, back.coins); Assert.Equal(JsonSerializer.Serialize(s, Json), JsonSerializer.Serialize(back, Json));
    }

    [Fact]
    public void A_broken_file_falls_back_to_the_copy_and_is_kept()
    {
        var save = Save(); var s = GorgeGame.Fresh(9); s.coins = 1; save.Store(s); s.coins = 2; save.Store(s); File.WriteAllText(File_, "{\"version\":1,\"da"); Assert.Equal(GorgeSave.From.Copy, save.Load(out var back)); Assert.Equal(1, back.coins); Assert.True(File.Exists(File_ + ".broken1"));
        File.WriteAllText(File_, "junk"); back.coins = 3; save.Store(back); Assert.Equal(GorgeSave.From.File, save.Load(out back)); Assert.Equal(3, back.coins); File.Delete(File_); Assert.Equal(GorgeSave.From.Copy, save.Load(out back)); Assert.Equal(1, back.coins);
    }

    [Fact]
    public void A_save_from_a_newer_game_is_left_alone()
    {
        var save = Save(); var s = GorgeGame.Fresh(9); s.version = GorgeState.Current + 1; save.Store(s); var text = File.ReadAllText(File_); Assert.Equal(GorgeSave.From.Newer, save.Load(out var none)); Assert.Null(none); Assert.Equal(text, File.ReadAllText(File_));
    }

    [Fact]
    public void Empty_words_from_Unity_mean_nothing()
    {
        var s = GorgeGame.Fresh(9); s.beds[0].crop = ""; s.players.Add(new PlayerState { key = "a", name = "a", holding = "", body = new Body { on = "", x = 0f, z = -5f } }); s.parcels[0].by = ""; var g = new GorgeGame(s); Assert.Null(g.State.beds[0].crop); Assert.Null(g.State.players[0].holding); Assert.Null(g.State.parcels[0].by);
    }

    [Fact]
    public void Every_word_the_rules_can_say_exists()
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(root, "Shared"))) root = Path.GetDirectoryName(root)!; var keys = new HashSet<string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Shared/Runtime/Gorge"), "*.cs")) if (!f.EndsWith("GorgeText.cs")) foreach (Match m in Regex.Matches(File.ReadAllText(f), "\"((?:no|yes)\\.\\w+)\"")) keys.Add(m.Groups[1].Value);
        foreach (var i in GorgeItems.All) keys.Add(i.Id); foreach (var b in GorgeStory.Beats) keys.Add((b.At.StartsWith("phone") ? "call." : "note.") + b.Id); for (var i = 0; i < 4; i++) keys.Add("call.old" + i);
        Assert.True(keys.Count > 70); Assert.Empty(keys.Where(k => !GorgeText.Has(k))); Assert.Equal("Βρήκες: πόμολο.", GorgeText.Of("got.doorknob"));
    }
}
