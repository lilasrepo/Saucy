using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility.Raii;
using Saucy.IPC;
namespace Saucy;

internal static class AutoRetainerIntegrationUi
{
    public static void Draw()
    {
        var pause = C.PauseForAutoRetainer;
        if (ImGui.Checkbox(TcLoc.L("Pause when retainers are ready (bell nearby)"), ref pause))
        {
            C.PauseForAutoRetainer = pause;
            C.Save();
        }

        ImGui.SameLine();
        ImGuiComponents.HelpMarker(
            TcLoc.T("Cuff-a-Cur and Out on a Limb only. When a placed summoning bell is in range " +
            "and AutoRetainer reports retainers ready, Saucy finishes the current game, opens the bell, runs " +
            "waits for Autoretainer to finish, then resumes."));

        if (!C.PauseForAutoRetainer)
        {
            return;
        }

        using var indent = ImRaii.PushIndent();

        if (AutoRetainerPause.IsHandling)
        {
            ImGui.TextDisabled(TcLoc.T("Waiting for AutoRetainer…"));
        }
        else if (AutoRetainerPause.IsBlocking)
        {
            ImGui.TextDisabled(TcLoc.T("Retainers ready — finishing current game…"));
        }
        else if (!AutoRetainerPause.HasBellInRange())
        {
            ImGui.TextDisabled(TcLoc.T("No placed summoning bell in range."));
        }

        ImGui.Dummy(new(0, 4));
        PluginDependenciesUi.Draw(
            "Optional plugin for retainer venture automation.",
            [AutoRetainerDependency()]);
    }

    private static PluginDependenciesUi.DependencyEntry AutoRetainerDependency() =>
        new(
            "AutoRetainer",
            IPCNames.AutoRetainer,
            "Collects and reassigns retainer ventures. Saucy enables it at the bell automatically.",
            "https://love.puni.sh/ment.json",
            [],
            () => AutoRetainerIpc.IsInstalled);
}
