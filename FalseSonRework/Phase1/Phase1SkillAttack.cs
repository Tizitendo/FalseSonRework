using BepInEx;
using EntityStates;
using EntityStates.FalseSonBoss;
using RoR2;
using RoR2.Projectile;
using System.Net.NetworkInformation;
using UnityEngine;
using static UnityEngine.UI.Image;
using UnityEngine.AddressableAssets;
using EntityStates.AffixVoid;
using Logger;

namespace FalseSonRework;

public class Phase1SkillAttack : RoR2.Orbs.Orb
{
    public static GameObject effectPrefab = Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/FalseSonBoss/PrimeDevastatorLightningOrbEffect.prefab").WaitForCompletion();
    
    public float blastRadius = 10; //10
    public GameObject lightningEffectPrefab; //Addressables.LoadAssetAsync<GameObject>("RoR2/DLC2/meridian/DisableSkillsLightning/FalseSonLightningStrikeImpactEffect.prefab").WaitForCompletion()
    //private const float skillDisableTiming = 420f;
    //private const float speed = 120f;

    protected bool isPlus;

    public override void Begin()
    {
        base.duration = base.distanceToTarget / 120f;
        EffectData effectData = new EffectData
        {
            origin = origin,
            genericFloat = base.duration
        };
        effectData.SetHurtBoxReference(target);
        EffectManager.SpawnEffect(effectPrefab, effectData, transmit: true);
    }

    public override void OnArrival()
    {
        base.OnArrival();
        CharacterBody body = target.healthComponent.body;
        if(isPlus) {
			if (SkillStealBuff.cleanseCoyoteTime + 3 < Time.time)
			{
				//body.AddBuff(DLC2Content.Buffs.DisableAllSkills);
				body.AddTimedBuff(DLC2Content.Buffs.DisableAllSkills, 420f);
			}
		} else {
            if (SkillStealBuff.cleanseCoyoteTime + 3 < Time.time)
            {
				body.AddTimedBuff(SkillStealBuff.disableSkillsBuff, 420f);
				//body.AddBuff(SkillStealBuff.disableSkillsBuff);
			}
			body.AddTimedBuff(SkillStealBuff.disableSkillsBuff, 420f);
			//body.AddBuff(SkillStealBuff.disableSkillsBuff);
		}

		if (body.hasAuthority)
		{
			Util.PlaySound("Play_env_meridian_primeDevestator_debuff", body.gameObject);
		}
		EffectManager.SpawnEffect(lightningEffectPrefab, new EffectData
        {
            origin = body.corePosition,
            scale = blastRadius
        }, transmit: true);
    }
}

public class Phase3SkillAttack : Phase1SkillAttack
{
	public override void Begin()
	{
		isPlus = true;
		base.Begin();
	}
}
