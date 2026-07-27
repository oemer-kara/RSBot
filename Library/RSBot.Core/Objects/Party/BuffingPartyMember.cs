using System;
using System.Collections.Generic;
using System.Linq;

namespace RSBot.Core.Objects.Party;

public class BuffingPartyMember
{
    /// <summary>
    ///     The player buffs
    /// </summary>
    public List<uint> Buffs;

    /// <summary>
    ///     The buffing player group
    /// </summary>
    public string Group;

    /// <summary>
    ///     The buffing player name
    /// </summary>
    public string Name;

    /// <summary>
    ///     The skills (from <see cref="Buffs" />) to cast as a heal instead of a regular buff, once
    ///     <see cref="HealThreshold" /> is reached. Empty means healing is disabled for this member.
    ///     When more than one is set, the first one that is not on cooldown is cast.
    /// </summary>
    public List<uint> HealSkillIds = new();

    /// <summary>
    ///     The HP% threshold that triggers casting one of the <see cref="HealSkillIds" />. 0 means healing is disabled.
    /// </summary>
    public byte HealThreshold;

    /// <summary>
    ///     Create instance of the <seealso cref="BuffingPartyMember" /> and deserialize settings obj
    /// </summary>
    /// <param name="obj"></param>
    public BuffingPartyMember(string obj)
    {
        var split = obj.Split(':');
        if (split.Length != 3 && split.Length != 5)
            throw new InvalidOperationException();

        Name = split[0];
        Group = split[1];
        Buffs = split[2].Split(',').Where(p => uint.TryParse(p, out _)).Select(p => uint.Parse(p)).ToList();

        if (split.Length == 5)
        {
            HealSkillIds = split[3].Split(',').Where(p => uint.TryParse(p, out _)).Select(p => uint.Parse(p)).ToList();
            HealThreshold = byte.TryParse(split[4], out var healThreshold) ? healThreshold : (byte)0;
        }
    }

    /// <summary>
    ///     Create instance of the <seealso cref="BuffingPartyMember" />
    /// </summary>
    /// <param name="obj"></param>
    public BuffingPartyMember()
    {
        Buffs = new List<uint>();
    }

    /// <summary>
    ///     Serialize the struct
    /// </summary>
    public string Serialize()
    {
        return $"{Name}:{Group}:{string.Join(",", Buffs)}:{string.Join(",", HealSkillIds)}:{HealThreshold};";
    }
}
