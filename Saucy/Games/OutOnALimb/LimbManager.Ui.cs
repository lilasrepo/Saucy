using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Components;
using ECommons.Automation.UIInput;
using ECommons.ImGuiMethods;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Saucy.Framework;
using System.Linq;
using static ECommons.GenericHelpers;
namespace Saucy.OutOnALimb;

public unsafe partial class LimbManager
{
    public void DrawSettings()
    {
        var save = false;

        var enabled = C.IsModuleEnabled(ModuleNames.OutOnALimb);
        if (ImGui.Checkbox(TcLoc.L("Enable"), ref enabled))
        {
            if (enabled && !IsAnyLimbMachineInRange())
            {
                DuoLog.Warning("No Out on a Limb machine nearby. Move closer to the machine.");
            }
            else
            {
                if (enabled)
                {
                    GoldSaucerRunSettingsUi.CommitDraftMatchCount(Machine);
                }

                ToggleModule(enabled);
                save |= true;
            }
        }

        ImGui.SameLine();
        ImGuiComponents.HelpMarker(
            TcLoc.T("Walk up to the Out on a Limb machine, set how many games to play, and Saucy runs them."));

        ImGui.Dummy(new(0, 4));

        GoldSaucerRunSettingsUi.Draw(
            GoldSaucerArcadeMachine.Limb,
            "Runs automatically when enabled at the Out on a Limb machine.");

        SaucyTheme.DrawCard(TcLoc.T("Options"), null, () =>
        {
            ImGui.Checkbox(TcLoc.L("Stop at next double-down"), ref Exit);
            ImGui.TextDisabled(TcLoc.T("Cashes out at the next double-down and disables automation after the reward."));
            ImGui.TextDisabled(TcLoc.T("Duty Finder ready also cashes out but leaves automation enabled."));
        });

        SaucyTheme.DrawCard(TcLoc.T("Tuning"), null, () =>
        {
            ImGui.SetNextItemWidth(120f);
            save |= ImGuiEx.EnumCombo(TcLoc.L("Difficulty"), ref Cfg.LimbDifficulty);

            ImGui.SetNextItemWidth(120f);
            save |= ImGui.DragInt(TcLoc.L("Step"), ref Cfg.Step, 0.05f);
            ImGui.SameLine();
            if (ImGui.Button(TcLoc.L("Default##step")))
            {
                Cfg.Step = new LimbConfig().Step;
                save = true;
            }

            ImGui.SameLine();
            ImGuiComponents.HelpMarker(
                TcLoc.T("Spacing between probed cursor positions when searching for the sweet spot. " +
                "Smaller = more precise but slower; the default works for most setups."));

            ImGui.SetNextItemWidth(120f);
            save |= ImGui.DragInt(TcLoc.L("Min seconds for another round"), ref Cfg.MinSecondsForAnotherRound, 0.5f);
            ImGui.SameLine();
            ImGuiComponents.HelpMarker(
                TcLoc.T("Always double down while the minigame timer is above this. Cash out when there is not enough time left for another round."));
        });

        if (save)
        {
            C.Save();
        }
    }

    public void DrawDebug()
    {
        {
            if (TryGetAddonByName<AtkUnitBase>("MiniGameAimg", out var addon) && IsAddonReady(addon))
            {
                var reference = addon->GetNodeById(NodeIDs[Cfg.LimbDifficulty]);
                var cursor = addon->GetNodeById(39);
                var iCursor = 400 - cursor->Height;
                if (iCursor > reference->Y && iCursor < reference->Y + Heights[Cfg.LimbDifficulty])
                {
                    ImGuiEx.Text(TcLoc.T("Cursor in target zone"));
                }

                ImGuiEx.Text(TcLoc.T($"Reference: {reference->Y}"));
                ImGuiEx.Text(TcLoc.T($"Cursor: {cursor->Height}"));
            }
        }
        {
            if (TryGetAddonByName<AtkUnitBase>("MiniGameBotanist", out var addon) && IsAddonReady(addon))
            {
                var button = addon->GetComponentButtonById(24);
                var cursor = GetCursor();
                ImGuiEx.Text(TcLoc.T($"Cursor: {cursor}"));
                ImGui.Checkbox(TcLoc.L("Only request"), ref OnlyRequest);
                ImGui.SetNextItemWidth(100f);
                ImGui.InputInt(TcLoc.L("Request input"), ref RequestInput);
                ImGui.SameLine();
                if (ImGui.Button(TcLoc.L("Request")))
                {
                    Request = RequestInput;
                }

                ImGui.SameLine();
                if (ImGui.Button(TcLoc.L("Reset")))
                {
                    Request = null;
                }

                ImGuiEx.Text(TcLoc.T($"Button enabled: {button->IsEnabled}"));
                ImGuiEx.Text(TcLoc.T($"Seconds remaining: {LimbArcadeTimer.TryGetSecondsRemaining()?.ToString() ?? "n/a"}"));
                {
                    var na = AtkStage.Instance()->GetNumberArrayData(NumberArrayType.GoldSaucerArcadeMachine);
                    if (na != null)
                    {
                        var parts = new string[8];
                        for (var i = 0; i < 8; i++)
                        {
                            parts[i] = $"[{i}]={na->IntArray[i]}";
                        }
                        ImGuiEx.Text(TcLoc.T($"NumberArray.GoldSaucerArcadeMachine: {string.Join(", ", parts)}"));
                    }
                }
                ImGuiEx.Text(TcLoc.T($"Health: {GetHealth(addon)}"));
                ImGuiEx.Text(TcLoc.T($"Hit pending: {GetHitPending(addon)}"));
                ImGuiEx.Text(TcLoc.T($"Pending: {PendingCursor}, previous health: {PreviousHealth}"));
                if (ImGui.Button(TcLoc.L("Click")))
                {
                    if (button->IsEnabled)
                    {
                        PendingCursor = cursor;
                        PreviousHealth = GetHealth(addon);
                        button->ClickAddonButton(addon);
                    }
                }

                ImGuiEx.Text(TcLoc.T($"Next: {Next}, MinIndex: {MinIndex}, rec={RecordMinIndex}"));
                ImGuiEx.Text(TcLoc.T($"Starting points:\n{StartingPoints.Print()}"));
                ImGuiEx.Text(TcLoc.T($"Results:\n{Results.Select(x => $"{x.Position}={x.Power}").Print("\n")}"));
            }
        }
        {
            if (SelectStringHelper.TryGetArcadeMenu(out var startMenu))
            {
                var entryCount = SelectStringHelper.TryGetArcadeMenuEntryCount(startMenu, out var count) ? count : -1;
                ImGuiEx.Text(
                    TcLoc.T($"SelectString arcade yes/no={SelectStringHelper.IsArcadeYesnoMenu(startMenu)} entries={entryCount}"));
            }

            ImGuiEx.Text(TcLoc.T($"Play X: {GoldSaucerArcadeRunSession.PlayXTimes(Machine)}"));
            ImGuiEx.Text(TcLoc.T($"Interact pending: {ArcadeMachineSession.IsInteractPending(Machine)}"));
            if (ArcadeMachineSession.GetInteractPendingAge(Machine) is { } interactAge)
            {
                ImGuiEx.Text(TcLoc.T($"Interact pending age: {interactAge.TotalSeconds:F1}s"));
            }
            ImGuiEx.Text(TcLoc.T($"Pending shutdown: {ArcadeMachineSession.IsPendingShutdown(Machine)}"));
            ImGuiEx.Text(TcLoc.T($"Playing final round: {ArcadeMachineSession.IsPlayingFinalRound(Machine)}"));
            ImGuiEx.Text(TcLoc.T($"Remaining: {GoldSaucerArcadeRunSession.GetRemaining(Machine)}"));
            ImGuiEx.Text(TcLoc.T($"Stop at double down (Exit): {Exit}"));
            ImGuiEx.Text(TcLoc.T($"Can automate yesno: {CanAutomateLimbYesno()}"));
            ImGuiEx.Text(TcLoc.T($"Duty finder defer: {GoldSaucerArcadeRunSession.IsStopForDutyFinder(Machine)}"));
            if (SelectYesnoHelper.TryGetVisible(out var yesno))
            {
                var isDoubleDown = SelectYesnoHelper.IsArcadeDoubleDownYesno(yesno);
                ImGuiEx.Text(TcLoc.T($"SelectYesno visible — double-down={isDoubleDown}"));
            }
            else
            {
                ImGuiEx.Text(TcLoc.T("SelectYesno: not visible"));
            }
        }
    }
}
