using BepInEx;
using EntityStates;
using EntityStates.Destructible;
using EntityStates.FalseSonBoss;
using EntityStates.PrimeMeridian;
using EntityStates.VagrantMonster;
using HG;

using Logger;
using R2API;
using Rewired.Utils;
using RiskOfOptions.Components.ColorPicker;
using RoR2;
using RoR2.CharacterAI;
using RoR2.Projectile;
using RoR2.Skills;
using RoR2BepInExPack.GameAssetPaths;
using System.Collections.Generic;
using System.Data.SqlTypes;
using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using static UnityEngine.UI.Image;

namespace FalseSonRework;

public static class SkillStealBuff
{
    public static BuffDef disableSkillsBuff;
    public static float cleanseCoyoteTime = 0;

    public static void HandleBuff()
    {
		create_skilltake_debuff();

		On.EntityStates.FalseSonBoss.Lightning1SpawnState.OnEnter += (orig, self) =>
		{
			foreach (PlayerCharacterMasterController instance in PlayerCharacterMasterController.instances)
			{
				if (!(instance == null))
				{
					CharacterBody body = instance.master.GetBody();
					if (!(body == null) && (bool)body.healthComponent && body.healthComponent.alive)
					{
						for (int i = 0; i <= body.GetBuffCount(disableSkillsBuff); i++)
						{
							body.RemoveBuff(disableSkillsBuff);
						}
					}
				}
			}
			orig(self);
		};

		On.RoR2.CharacterBody.RecalculateStats += (orig, self) =>
		{
			int numBuffs = self.GetBuffCount(disableSkillsBuff);
			while (numBuffs > 4)
			{
				self.RemoveBuff(disableSkillsBuff);
				numBuffs--;
			}
			//if(self.HasBuff(DLC2Content.Buffs.DisableAllSkills)) {
			//	numBuffs = 4;
			//}
			List<GenericSkill> enabledSkills = new List<GenericSkill>();
			List<GenericSkill> disabledSkills = new List<GenericSkill>();


			if (self.skillLocator.primary != null && self.skillLocator.secondary != null &&
			self.skillLocator.utility != null && self.skillLocator.special != null)
			{
				if (self.skillLocator.primary.currentSkillOverride != 0)
				{
					enabledSkills.Add(self.skillLocator.primary);
				}
				else
				{
					disabledSkills.Add(self.skillLocator.primary);
				}
				if (self.skillLocator.secondary.currentSkillOverride != 0)
				{
					enabledSkills.Add(self.skillLocator.secondary);
				}
				else
				{
					disabledSkills.Add(self.skillLocator.secondary);
				}
				if (self.skillLocator.utility.currentSkillOverride != 0)
				{
					enabledSkills.Add(self.skillLocator.utility);
				}
				else
				{
					disabledSkills.Add(self.skillLocator.utility);
				}
				if (self.skillLocator.special.currentSkillOverride != 0)
				{
					enabledSkills.Add(self.skillLocator.special);
				}
				else
				{
					disabledSkills.Add(self.skillLocator.special);
				}
			}

			orig(self);
			if (self.HasBuff(DLC2Content.Buffs.DisableAllSkills))
			{
				return;
			}

			if (numBuffs > 0)
			{
				self.allSkillsDisabled = true;
				if (self.hasAuthority)
				{
					//Util.PlaySound("Play_env_meridian_primeDevestator_debuff", base.gameObject);
					self.screenDamageSkillsDisabled = new RoR2.PostProcessing.ScreenDamageCalculatorDisabledSkills();
					self.healthComponent.screenDamageCalculator = self.screenDamageSkillsDisabled;
				}
			}
			else
			//if (!self.HasBuff(DLC2Content.Buffs.DisableAllSkills))
			{
				self.allSkillsDisabled = false;
				if (self.screenDamageSkillsDisabled != null && self.hasAuthority)
				{
					if (self.healthComponent.screenDamageCalculator == self.screenDamageSkillsDisabled)
					{
						self.healthComponent.screenDamageCalculator = null;
					}
					self.screenDamageSkillsDisabled.End();
				}
			}

			SkillDef disabledSkill = RoR2.CharacterBody.CommonAssets.disabledSkill;
			if (self.hasAuthority)
			{
				for (int i = disabledSkills.Count; i < numBuffs && enabledSkills.Count > 0; i++)
				{
					int random = Random.Range(0, enabledSkills.Count);
					enabledSkills[random].SetSkillOverride(self.gameObject, disabledSkill, GenericSkill.SkillOverridePriority.Contextual);
					enabledSkills.RemoveAt(random);
				}
				for (int i = disabledSkills.Count; i > numBuffs && disabledSkills.Count > 0; i--)
				{
					int random = Random.Range(0, disabledSkills.Count);
					disabledSkills[random].UnsetSkillOverride(self.gameObject, disabledSkill, GenericSkill.SkillOverridePriority.Contextual);
					disabledSkills.RemoveAt(random);
				}
			}
		};

		On.EntityStates.Geode.GeodeShatter.HandleCleanseNearbyPlayers += (orig, self) =>
		{
			List<HurtBox> players = CollectionPool<HurtBox, List<HurtBox>>.RentCollection();
			self.SearchForPlayers(players);
			int[] buffcounts = new int[players.Count];
			for (int i = 0; i < players.Count; i++)
			{
				HurtBox hurtBox = players[i];
				CharacterBody body = hurtBox.healthComponent.body;
				bool isPlayerControlled = body.isPlayerControlled;
				if ((bool)hurtBox && hurtBox.healthComponent.alive && isPlayerControlled)
				{
					buffcounts[i] = body.GetBuffCount(disableSkillsBuff);
				}
			}
			orig(self);
			for (int i = 0; i < players.Count; i++)
			{
				HurtBox hurtBox = players[i];
				CharacterBody body = hurtBox.healthComponent.body;
				bool isPlayerControlled = body.isPlayerControlled;
				if ((bool)hurtBox && hurtBox.healthComponent.alive && isPlayerControlled)
				{
					for (int j = buffcounts[i] - body.GetBuffCount(disableSkillsBuff); j > 0; j--)
					{
						body.AddBuff(disableSkillsBuff);
					}
				}
			}
			CollectionPool<HurtBox, List<HurtBox>>.ReturnCollection(players);
		};

		On.EntityStates.Geode.GeodeShatter.OnEnter += (orig, self) =>
		{
			orig(self);
			foreach (PlayerCharacterMasterController player in PlayerCharacterMasterController.instances)
			{
				if (!(player == null))
				{
					CharacterBody body = player.master.GetBody();
					if (body != null && body.healthComponent && body.healthComponent.alive)
					{
						if(body.HasBuff(disableSkillsBuff)) {
							Util.PlaySound("Play_env_meridian_geode_cleanse_debuff", body.gameObject);
							body.RemoveBuff(disableSkillsBuff);
						}
						if (body.HasBuff(DLC2Content.Buffs.DisableAllSkills))
						{
							body.RemoveBuff(DLC2Content.Buffs.DisableAllSkills);
							Util.PlaySound("Play_env_meridian_geode_cleanse_debuff", body.gameObject);
							body.healthComponent.AddBarrier(body.healthComponent.fullHealth * self.geodeController.barrierToHealthPercentage);
							body.AddBuff(DLC2Content.Buffs.GeodeBuff);
							Util.CleanseBody(body, removeDebuffs: true, removeBuffs: false, removeCooldownBuffs: true, removeDots: true, removeStun: true, removeNearbyProjectiles: true);
						}
						if (!body.HasBuff(DLC2Content.Buffs.DisableAllSkills) && !body.HasBuff(disableSkillsBuff))
						{
							cleanseCoyoteTime = Time.time;
						}
					}
				}
			}
		};
	}

	static void create_skilltake_debuff()
	{
		disableSkillsBuff = ScriptableObject.CreateInstance<BuffDef>();
		disableSkillsBuff.iconSprite = Addressables.LoadAssetAsync<Sprite>("RoR2/DLC2/texBuffDisableAllSkillsIcon.png").WaitForCompletion();
		disableSkillsBuff.canStack = true;
		disableSkillsBuff.isDebuff = true;
		disableSkillsBuff.isDOT = false;
		disableSkillsBuff.ignoreGrowthNectar = true;
		disableSkillsBuff.isCooldown = false;
		disableSkillsBuff.isHidden = false;
		disableSkillsBuff.flags = BuffDef.Flags.NONE;
		ContentAddition.AddBuffDef(disableSkillsBuff);
	}
}
