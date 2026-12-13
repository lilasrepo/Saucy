using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;
namespace Saucy.TripleTriad;

internal static class TriadDeckOptimizerStatusUi
{
    public static void DrawInline(string? contextLabel = null)
    {
        if (!TriadRun.ShouldBuildOptimizedDeck() ||
            !TriadDeckOptimizerJobs.TryGetActive(out var job))
        {
            return;
        }

        DrawActiveJob(job, contextLabel);
    }

    private static void DrawActiveJob(TriadDeckOptimizerJobSnapshot job, string? contextLabel)
    {
        ImGui.Spacing();

        var header = string.IsNullOrEmpty(contextLabel)
            ? $"Building deck for {job.NpcName}…"
            : $"{contextLabel}: {job.NpcName}";

        SaucyTheme.TextWarning(header);

        var openingLabel = job.FormatBestWinChance();
        if (!string.IsNullOrEmpty(openingLabel))
        {
            ImGui.Text(TcLoc.T($"Opening win chance: {openingLabel}"));
            if (job.OpeningEvalInFlight)
            {
                ImGui.SameLine();
                ImGui.TextDisabled(TcLoc.T("(updating…)"));
            }
        }
        else if (job.OpeningEvalInFlight)
        {
            ImGui.TextDisabled(TcLoc.T("Opening win chance: calculating…"));
        }

        var progress = Math.Clamp(job.ProgressPercent, 0, 100) / 100f;
        ImGui.ProgressBar(progress, new Vector2(-1, 0));

        ImGui.TextDisabled(TcLoc.T($"Cards owned: {job.NumOwnedCards:N0}"));
        ImGui.TextDisabled(TcLoc.T($"Possible decks: {job.NumPossibleDecksDesc}"));
        ImGui.TextDisabled(TcLoc.T($"Tested: {job.NumTestedDecksDesc}"));
        ImGui.TextDisabled(TcLoc.T($"Progress: {job.ProgressPercent}%"));
        ImGui.TextDisabled(TcLoc.T($"Time left: {job.FormatTimeLeftDesc()}"));

        if (ImGui.Button(TcLoc.L("Cancel build"), new(-1, 0)))
        {
            TriadRun.CancelDeckOptimizerJob(userCancelled: true);
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(TcLoc.T("Stops the current background deck build."));
        }
    }
}
