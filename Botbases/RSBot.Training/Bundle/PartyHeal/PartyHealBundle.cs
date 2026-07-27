using System;
using System.Collections.Generic;
using System.Linq;
using RSBot.Core;
using RSBot.Core.Components;
using RSBot.Core.Event;
using RSBot.Core.Objects;
using RSBot.Core.Objects.Party;

namespace RSBot.Training.Bundle.PartyHeal;

internal class PartyHealBundle : IBundle
{
    /// <summary>
    ///     The last healed party members
    /// </summary>
    private readonly Dictionary<string, int> _lastHealedTick = new();

    /// <summary>
    ///     The configured buffing party members (only entries with <see cref="BuffingPartyMember.HealSkillIds" /> set are healed)
    /// </summary>
    private List<BuffingPartyMember> _buffingPartyMembers = new();

    /// <summary>
    ///     Initialize the instance of <seealso cref="PartyHealBundle" />
    /// </summary>
    public PartyHealBundle()
    {
        EventManager.SubscribeEvent("OnPartyBuffSettingsChanged", Refresh);
    }

    public void Invoke()
    {
        if (Game.Party == null || Game.Party.Members == null || Game.Player.HasActiveVehicle)
            return;

        if (_buffingPartyMembers.Count == 0)
            return;

        var healDelay = PlayerConfig.Get<ushort>("RSBot.Skills.numHealDelay", 5);

        foreach (var buffingMember in _buffingPartyMembers)
        {
            if (buffingMember.HealSkillIds.Count == 0 || buffingMember.HealThreshold == 0)
                continue;

            var healSkill = buffingMember.HealSkillIds
                .Select(Game.Player.Skills.GetSkillInfoById)
                .FirstOrDefault(skill => skill != null && !skill.HasCooldown);

            if (healSkill == null)
                continue;

            var member = Game.Party.Members.Find(p => p.Name == buffingMember.Name);
            if (member == null)
                continue;

            if (member.Player?.State.LifeState == LifeState.Dead)
                continue;

            // member.Player.Record resolves to the character *model's* static reference row, not the
            // player's real per-level max HP, so it can't be used to compute a real HP%. The party
            // protocol already reports a reliable 0-100% HP value in the high nibble of HealthMana.
            var healthPercent = (member.HealthMana >> 4) * 10;

            if (healthPercent > buffingMember.HealThreshold)
                continue;

            if (
                _lastHealedTick.TryGetValue(member.Name, out var lastTick)
                && Kernel.TickCount - lastTick < healDelay * 1000
            )
                continue;

            _lastHealedTick[member.Name] = Kernel.TickCount;

            Log.Status($"Healing party member {member.Name}");
            healSkill.Cast(member.Player?.UniqueId ?? member.MemberId, true);
        }
    }

    /// <summary>
    ///     Refreshes this instance.
    /// </summary>
    public void Refresh()
    {
        var members = new List<BuffingPartyMember>();

        var settings = PlayerConfig.Get("RSBot.Party.Buffing", string.Empty);
        var collection = settings.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (var item in collection)
            members.Add(new BuffingPartyMember(item));

        _buffingPartyMembers = members;
    }

    public void Stop()
    {
        //Nothing to do here
    }
}
