using System.Globalization;
using System.Text.RegularExpressions;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests;

public class GorgeFieldShaderTests
{
    private static string Shader(string name)
    {
        var at = new DirectoryInfo(AppContext.BaseDirectory);
        while (at != null && !Directory.Exists(Path.Combine(at.FullName, "Client", "Assets"))) at = at.Parent;
        return File.ReadAllText(Path.Combine(at!.FullName, "Client", "Assets", "Gorge", "Magic", "Shaders", name));
    }

    private static float Define(string source, string name) =>
        float.Parse(Regex.Match(source, "#define " + name + @"\s+([0-9.]+)").Groups[1].Value, CultureInfo.InvariantCulture);

    [Fact]
    public void The_shader_blows_with_the_same_numbers_as_the_rules()
    {
        var hlsl = Shader("GorgeWind.hlsl");
        var same = new (string, float)[] {
            ("GORGE_DIR_X", GorgeWind.DirX), ("GORGE_DIR_Z", GorgeWind.DirZ), ("GORGE_VEER", GorgeWind.Veer), ("GORGE_VEER_PACE", GorgeWind.VeerPace),
            ("GORGE_GUST_PACE", GorgeWind.GustPace), ("GORGE_LONG", GorgeWind.Long), ("GORGE_SHORT", GorgeWind.Short), ("GORGE_BREATH", GorgeWind.Breath),
            ("GORGE_BREATH_DROP", GorgeWind.BreathDrop), ("GORGE_BREATH_LIFT", GorgeWind.BreathLift), ("GORGE_DEEP_CALM", GorgeWind.DeepCalm), ("GORGE_DEEP", GorgeWind.Deep) };
        foreach (var (name, value) in same) Assert.Equal(value, Define(hlsl, name), 5);
    }

    [Fact]
    public void The_shader_has_room_for_every_ripple()
    {
        var hlsl = Shader("RimField.hlsl");
        Assert.Equal(GorgeRipples.Full, (int)Define(hlsl, "GORGE_RIPPLES"));
        Assert.Equal(GorgeRipple.Rise, Define(hlsl, "GORGE_RISE"), 5);
    }
}
