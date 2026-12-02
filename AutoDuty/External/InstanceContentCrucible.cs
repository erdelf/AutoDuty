namespace AutoDuty.External;

using Dalamud.Hooking;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;

public static class InstanceContentCrucible
{
    public unsafe delegate void UseItemDelegate(InstanceContentDirector*  thisPtr, uint slot, int beastId);
    public unsafe delegate void SellItemDelegate(InstanceContentDirector* thisPtr, uint slot);
    public unsafe delegate void SellGearDelegate(InstanceContentDirector* thisPtr, uint slot);

    private static Hook<UseItemDelegate> useItemDelegate = null!;
    private static Hook<SellItemDelegate> sellItemDelegate = null!;
    private static Hook<SellGearDelegate> sellGearDelegate = null!;


    static unsafe InstanceContentCrucible()
    {
        useItemDelegate ??= Svc.Hook.HookFromSignature<UseItemDelegate>("E8 ?? ?? ?? ?? 83 7F 44 00 48 8D 57 44", UseItem);
        useItemDelegate.Enable();

        //sellItemDelegate ??= Svc.Hook.HookFromSignature<SellItemDelegate>("83 FA 0A 73 ?? 8B C2 4C 8D 04 40 66 42 83 BC 81 84 23 00 00 00 74 ?? 45 33 C9 44 8B C2 41 8D 51 04", SellItem);
        sellItemDelegate ??= Svc.Hook.HookFromSignature<SellItemDelegate>("E8 ?? ?? ?? ?? EB ?? 83 F9 ?? 73", SellItem);
        sellItemDelegate.Enable();
        //sellGearDelegate ??= Svc.Hook.HookFromSignature<SellGearDelegate>("83 FA 0A 73 ?? 8B C2 4C 8D 04 40 66 42 83 BC 81 0C 23 00 00 00 74 ?? 45 33 C9 44 8B C2 41 8D 51 05", SellGear);
        sellGearDelegate ??= Svc.Hook.HookFromSignature<SellGearDelegate>("E8 ?? ?? ?? ?? 84 C0 75 ?? 41 C7 86", SellGear);
        sellGearDelegate.Enable();
    }

    public static void Dispose()
    {
        useItemDelegate?.Dispose();
        sellItemDelegate?.Dispose();
        sellGearDelegate?.Dispose();
    }

    public static unsafe void UseItem(uint slot, int beastId)
    {
        if (!useItemDelegate.IsEnabled)
        {
            InteropGenerator.Runtime.ThrowHelper.ThrowNullAddress("InstanceContentCrucible.UseItem", "E8 ?? ?? ?? ?? 83 7F 44 00 48 8D 57 44");
        }
        UseItem(EventFramework.Instance()->GetInstanceContentDirector(), slot, beastId);
    }

    private static unsafe void UseItem(InstanceContentDirector* instance, uint slot, int beastId) => 
        useItemDelegate.OriginalDisposeSafe(instance, slot, beastId);

    public static unsafe void SellItem(uint slot)
    {
        if (!sellItemDelegate.IsEnabled)
            InteropGenerator.Runtime.ThrowHelper.ThrowNullAddress("InstanceContentCrucible.SellItem", "...");
        SellItem(EventFramework.Instance()->GetInstanceContentDirector(), slot);
    }
    private static unsafe void SellItem(InstanceContentDirector* instance, uint slot) =>
        sellItemDelegate.OriginalDisposeSafe(instance, slot);

    public static unsafe void SellGear(uint slot)
    {
        if (!sellGearDelegate.IsEnabled)
            InteropGenerator.Runtime.ThrowHelper.ThrowNullAddress("InstanceContentCrucible.SellGear", "...");
        SellGear(EventFramework.Instance()->GetInstanceContentDirector(), slot);
    }

    private static unsafe void SellGear(InstanceContentDirector* instance, uint slot) =>
        sellGearDelegate.OriginalDisposeSafe(instance, slot);
}