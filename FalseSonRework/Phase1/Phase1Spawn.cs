using BepInEx;
using EntityStates;
using EntityStates.FalseSonBoss;
using RoR2;
using System.Net.NetworkInformation;
using UnityEngine;

namespace FalseSonRework;

public class Phase1Spawn : BaseState
{
    private float baseAnimDuration = 2f;
    private float baseSpawnDuration = 3f; //4
    private GameObject spawnEffect;
    private float vfxSize = 6f;
    private bool playedSFX;

    public override void OnEnter()
    {
        base.OnEnter();
        Util.PlaySound("Play_boss_falseson_spawn", base.gameObject);
        Util.PlaySound("Play_boss_falseson_VO_anger", base.gameObject);
        PlayAnimation("Body", "Phase1Spawn", "StepBrothersPrep.playbackRate", baseAnimDuration);
        Phase1Devastator.lastActivate = -90;
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        if (base.fixedAge > 1f && !playedSFX)
        {
            Util.PlaySound("Play_boss_falseson_VO_anger", base.gameObject);
            playedSFX = true;
        }
        if (base.fixedAge > baseSpawnDuration)
        {
            outer.SetNextState(new Phase1Devastator());
        }
    }
}
