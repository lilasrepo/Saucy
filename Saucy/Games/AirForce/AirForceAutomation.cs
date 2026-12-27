using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons;
using ECommons.Automation;
using ECommons.GameHelpers;
using ECommons.WindowsFormsReflector;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System;
using System.Linq;
using System.Numerics;
namespace Saucy.AirForce;

public class AirForceOne : Framework.Module
{
    public override string InternalName => ModuleNames.AirForceOne;
    public override string Name => "Air Force One";

    public override void Enable()
    {
        Svc.Framework.Update += OnFrameworkUpdate;
    }

    public override void Disable() => Svc.Framework.Update -= OnFrameworkUpdate;

    private static void OnFrameworkUpdate(IFramework _) => AirForceAutomation.OnUpdate();
}

public static unsafe class AirForceAutomation
{
    private const long MinShotIntervalMs = 250;
    private const int ResultMgpValueIndex = 2;

    private static readonly uint[] TargetBaseIds = [2009678, 2009676, 2009677, 2015180, 2015179, 2015178];
    private static long LastShotAt;

    private static bool resultRecorded;

    private static void TrackResultScreen()
    {
        if (!GenericHelpers.TryGetAddonByName("RideShootingResult", out AtkUnitBase* result) || !result->IsReady())
        {
            resultRecorded = false;
            return;
        }

        if (resultRecorded || result->AtkValuesCount <= ResultMgpValueIndex)
        {
            return;
        }

        var mgp = (int)result->AtkValues[ResultMgpValueIndex].UInt;
        resultRecorded = true;
        StatsSessionClock.MarkAirForceActive();
        C.UpdateStats(stats =>
        {
            stats.AirForceMGP += StatsBonusHelper.ApplyMgpBonus(mgp);
            stats.AirForceGamesPlayed++;
        });
        C.Save();
        result->FireCallbackInt(-1);
    }

    public static void OnUpdate()
    {
        if (!C.IsModuleEnabled(ModuleNames.AirForceOne))
        {
            return;
        }
        TrackResultScreen();

        var inDuty = Svc.Condition[ConditionFlag.BoundByDuty95] &&
                     GenericHelpers.TryGetAddonByName("RideShooting", out AtkUnitBase* addon) &&
                     addon->IsReady();

        if (inDuty)
        {
            var now = Environment.TickCount64;
            if (now - LastShotAt < MinShotIntervalMs)
            {
                return;
            }

            if (ShootNearestTarget())
            {
                LastShotAt = now;
            }
        }
    }

    // porting-note(api13): upstream calls a function (FireCachedTarget) that is not in the TC exe. This is the older way:
    // aim at the target on screen, then press the shoot key.
    private static bool ShootNearestTarget()
    {
        foreach (var target in Svc.Objects.OfType<IEventObj>().Where(x => TargetBaseIds.Contains(x.DataId) && IsActiveTarget(x)).OrderBy(Player.DistanceTo))
        {
            if (Svc.GameGui.WorldToScreen(target.Position, out var screen) && TrySetScreenAim(screen))
            {
                Svc.Framework.RunOnTick(() => WindowsKeypress.SendKeypress(Keys.Space), delayTicks: 1);
                return true;
            }
        }

        return false;
    }

    // IEventObj.AnimationId is not in Dalamud 13: EventObject.SharedTimelineState, two bytes the TC client keeps at 0x1B2.
    private static bool IsActiveTarget(IEventObj obj) => *(ushort*)(obj.Address + 0x1B2) == 1;

    private static bool TrySetScreenAim(Vector2 screen)
    {
        var agent = AgentModule.Instance()->GetAgentByInternalId(AgentId.RideShooting);
        var handler = agent == null ? null : *(byte**)((byte*)agent + 0x30);
        if (handler == null)
        {
            return false;
        }

        *(Vector2*)(handler + 0xC70) = screen;
        return true;
    }
}
