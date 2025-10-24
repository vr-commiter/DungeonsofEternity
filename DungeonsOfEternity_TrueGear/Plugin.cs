using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using MyTrueGear;
using Othergate.FX;
using Sauron;
using System;
using System.Collections.Generic;
using UnityEngine;
using Valve.VR.InteractionSystem;

namespace DungeonsOfEternity_TrueGear;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log;
    private static bool lastIsJumping = false;

    private static TrueGearMod _TrueGear;

    private static bool isLeftHandShield = false;
    private static bool isRightHandShield = false;

    private static bool isLeftHandPotion = false;
    private static bool isRightHandPotion = false;
    
    private static float leftHanpticTime = 0;
    private static float rightHanpticTime = 0;
    private static float slidingTime = 0;
    private static bool isHandHaveSpear = false;
    private static float crossbowProgress = 0;
    private static float crossbowTime = 0;
    private static bool lastIsGrounded = false;

    public override void Load()
    {
        // Plugin startup logic
        Log = base.Log;

        Harmony.CreateAndPatchAll(typeof(Plugin));
        _TrueGear = new TrueGearMod();

        Log.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
    }

    public static KeyValuePair<float, float> GetEnemyDirection(Transform player, Vector3 enemy)
    {
        Vector3 toEnemy = enemy - player.position;
        toEnemy.y = 0; // 忽略垂直方向

        if (toEnemy == Vector3.zero)
            return new KeyValuePair<float, float>(0, 0); ; // 敌人与玩家重合时的处理

        Vector3 playerForward = player.forward;
        playerForward.y = 0;
        playerForward.Normalize();
        toEnemy.Normalize();
        // 计算顺时针角度（-180 到 180）
        float clockwiseAngle = Vector3.SignedAngle(playerForward, toEnemy, Vector3.up);
        // 转换为逆时针角度（0 到 360）
        float counterClockwiseAngle = (360 - clockwiseAngle) % 360;
        float verticalDifference = enemy.y - player.position.y;
        return new KeyValuePair<float, float>(counterClockwiseAngle, verticalDifference);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(BhapticsManager), "Play")]
    private static void BhapticsManager_Play_Postfix(BhapticsManager __instance, BhapticsFX def, float intensity, float duration, float angleX, float offsetY)
    {
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("BhapticsManagerPlay");
        if (def.bhapticsEvent.Contains("teleporter_pad"))
        {
            if (def.bhapticsEvent.Contains("_activate"))
            {
                Log.LogInfo("StartTeleporterPad");
                _TrueGear.StartTeleporterPad();
            }
            else if (def.bhapticsEvent.Contains("_deactivate"))
            {
                Log.LogInfo("StopTeleporterPad");
                _TrueGear.StopTeleporterPad();
            }
        }
        else if (def.bhapticsEvent.Contains("player_teleport"))
        {
            Log.LogInfo("PlayerTeleport");
            _TrueGear.StopTeleporterPad();
            _TrueGear.Play("PlayerTeleport");
        }
        else if (def.bhapticsEvent == "player_potion_pool")
        {
            Log.LogInfo("PlayerHealing");
            _TrueGear.Play("PlayerHealing");
        }
        else if (def.bhapticsEvent.Contains("inventory"))
        {
            if (def.bhapticsEvent.Contains("expand"))
            {
                Log.LogInfo("ExpandInventory");
                _TrueGear.Play("ExpandInventory");
            }
            else if (def.bhapticsEvent.Contains("collapse"))
            {
                Log.LogInfo("CollapseInventory");
                _TrueGear.Play("CollapseInventory");
            }
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(BhapticsManager), "PlayHanded",new Type[] { typeof(Handedness), typeof(HandedHapticsPair), typeof(float), typeof(float), typeof(float), typeof(float) })]
    private static void BhapticsManager_PlayHanded1_Postfix(BhapticsManager __instance, Handedness handedness, HandedHapticsPair pair, float intensity, float duration, float angleX, float offsetY)
    {
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("BhapticsManagerPlayHanded1");
        if (handedness == Handedness.Left)
        {
            if (pair.left.bhapticsEvent.Contains("gain_goldcoin"))
            {
                Log.LogInfo("LeftHandGainCoin");
                _TrueGear.Play("LeftHandGainCoin");
            }
            else if (pair.left.bhapticsEvent.Contains("climbing"))
            {
                Log.LogInfo("LeftHandGrabItem");
                _TrueGear.Play("LeftHandGrabItem");
            }
            else if (pair.left.bhapticsEvent.Contains("recoil"))
            {
                if (pair.left.bhapticsEvent.Contains("_arms"))
                {
                    Log.LogInfo("LeftArmHaptic");
                    _TrueGear.Play("LeftArmHaptic");
                }
                if (pair.left.bhapticsEvent.Contains("weak"))
                {
                    Log.LogInfo("LeftHandWeakHit");
                    _TrueGear.Play("LeftHandWeakHit");
                }
                else if (pair.left.bhapticsEvent.Contains("normal"))
                {
                    Log.LogInfo("LeftHandNormalHit");
                    _TrueGear.Play("LeftHandNormalHit");
                }
                else if (pair.left.bhapticsEvent.Contains("strong"))
                {
                    Log.LogInfo("LeftHandStrongHit");
                    _TrueGear.Play("LeftHandStrongHit");
                }
            }
            else if (isLeftHandShield && pair.left.bhapticsEvent == "")
            {
                Log.LogInfo("LeftHandShieldBlock");
                _TrueGear.Play("LeftHandShieldBlock");
            }
        }
        else
        {
            if (pair.right.bhapticsEvent.Contains("gain_goldcoin"))
            {
                Log.LogInfo("RightHandGainCoin");
                _TrueGear.Play("RightHandGainCoin");
            }
            else if (pair.right.bhapticsEvent.Contains("climbing"))
            {
                Log.LogInfo("RightHandGrabItem");
                _TrueGear.Play("RightHandGrabItem");
            }
            else if (pair.right.bhapticsEvent.Contains("recoil"))
            {
                if (pair.right.bhapticsEvent.Contains("_arms"))
                {
                    Log.LogInfo("RightArmHaptic");
                    _TrueGear.Play("RightArmHaptic");
                }
                if (pair.right.bhapticsEvent.Contains("weak"))
                {
                    Log.LogInfo("RightHandWeakHit");
                    _TrueGear.Play("RightHandWeakHit");
                }
                else if (pair.right.bhapticsEvent.Contains("normal"))
                {
                    Log.LogInfo("RightHandNormalHit");
                    _TrueGear.Play("RightHandNormalHit");
                }
                else if (pair.right.bhapticsEvent.Contains("strong"))
                {
                    Log.LogInfo("RightHandStrongHit");
                    _TrueGear.Play("RightHandStrongHit");
                }
            }
            else if (isRightHandShield && pair.right.bhapticsEvent == "")
            {
                Log.LogInfo("RightHandShieldBlock");
                _TrueGear.Play("RightHandShieldBlock");
            }
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(AvatarPlayer), "OnKilled")]
    private static void AvatarPlayer_OnKilled_Postfix(AvatarPlayer __instance)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("PlayerDeath");
        _TrueGear.StopHeartBeat();
        _TrueGear.Play("PlayerDeath");
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Bow), "AddAttachment")]
    private static void Bow_AddAttachment_Postfix(Bow __instance, Prop prop, bool __result)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        if (!__result)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("StartBowPull");
        _TrueGear.StartBowPull();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Bow), "RemoveAttachment")]
    private static void Bow_RemoveAttachment_Postfix(Bow __instance, Prop prop, bool __result)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        if (!__result)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("StopBowPull");
        _TrueGear.StopBowPull();
    }


    [HarmonyPostfix, HarmonyPatch(typeof(Holster), "OnHolster")]
    private static void Holster_OnHolster_Postfix(Holster __instance, Prop prop)
    {
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("OnHolster");
        if (__instance.index == 0)
        {
            Log.LogInfo("LeftHipSlotInputItem");
            _TrueGear.Play("LeftHipSlotInputItem");
        }
        else if (__instance.index == 1)
        {
            Log.LogInfo("RightHipSlotInputItem");
            _TrueGear.Play("RightHipSlotInputItem");
        }
        else if (__instance.index == 3)
        {
            Log.LogInfo("BackSlotInputItem");
            _TrueGear.Play("BackSlotInputItem");
        }
        else if (__instance.index == 4)
        {
            Log.LogInfo("ChestSlotInputItem");
            _TrueGear.Play("ChestSlotInputItem");
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Holster), "OnRemove")]
    private static void Holster_OnRemove_Postfix(Holster __instance, Prop prop)
    {
        
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("OnRemove");
        if (__instance.index == 0)
        {
            Log.LogInfo("LeftHipSlotOutputItem");
            _TrueGear.Play("LeftHipSlotOutputItem");
        }
        else if (__instance.index == 1)
        {
            Log.LogInfo("RightHipSlotOutputItem");
            _TrueGear.Play("RightHipSlotOutputItem");
        }
        else if (__instance.index == 2 || __instance.index == 3)
        {
            Log.LogInfo("BackSlotOutputItem");
            _TrueGear.Play("BackSlotOutputItem");
        }
        else if (__instance.index == 4)
        {
            Log.LogInfo("ChestSlotOutputItem");
            _TrueGear.Play("ChestSlotOutputItem");
        }
    }


    [HarmonyPostfix, HarmonyPatch(typeof(AvatarPlayer), "SpawnLocalPlayer")]
    private static void AvatarPlayer_SpawnLocalPlayer_Postfix(AvatarPlayer __instance)
    {
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("PlayerSpawn");
        _TrueGear.Play("PlayerSpawn");
    }

    [HarmonyPostfix, HarmonyPatch(typeof(VRPlayerControl), "UpdateJumping")]
    private static void VRPlayerControl_UpdateJumping_Postfix(VRPlayerControl __instance)
    {
        if (lastIsJumping != __instance.isJumping)
        {
            if (__instance.isJumping)
            {
                Log.LogInfo("----------------------------------------------");
                Log.LogInfo("PlayerJump");
                _TrueGear.Play("PlayerJump");
            }
            lastIsJumping = __instance.isJumping;
        }
        if (lastIsGrounded != __instance.isGrounded)
        {
            if (__instance.isGrounded)
            {
                Log.LogInfo("----------------------------------------------");
                Log.LogInfo("PlayerLanding");
                _TrueGear.Play("PlayerLanding");
            }
            lastIsGrounded = __instance.isGrounded;
        }
    }


    [HarmonyPostfix, HarmonyPatch(typeof(VRPlayerControl), "Sit")]
    private static void VRPlayerControl_Sit_Postfix(VRPlayerControl __instance)
    {
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("PlayerSit");
        _TrueGear.Play("PlayerSit");
    }

    [HarmonyPostfix, HarmonyPatch(typeof(WeaponStaff), "Recoil")]
    private static void WeaponStaff_Recoil_Postfix(WeaponStaff __instance)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("Recoil");
        if (__instance.owner.handedness == Handedness.Left)
        {
            _TrueGear.StopLeftHandStaffBeam();
            Log.LogInfo("LeftHandStaffShoot");
            _TrueGear.Play("LeftHandStaffShoot");
        }
        else
        {
            _TrueGear.StopRightHandStaffBeam();
            Log.LogInfo("RightHandStaffShoot");
            _TrueGear.Play("RightHandStaffShoot");
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Arrow), "Launch")]
    private static void Arrow_Launch_Postfix(Arrow __instance, float velocityMag, Bow bow)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("Launch");
        if (__instance.owner.handedness == Handedness.Left)
        {
            Log.LogInfo("LeftHandBowShoot");
            _TrueGear.Play("LeftHandBowShoot");
        }
        else
        {
            Log.LogInfo("RightHandBowShoot");
            _TrueGear.Play("RightHandBowShoot");
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Crossbow), "OnBoltLoading")]
    private static void Crossbow_OnBoltLoading_Postfix(Crossbow __instance, float progress)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        if (crossbowProgress == progress)
        {
            return;
        }
        crossbowProgress = progress;
        if (Time.time - crossbowTime < 0.1f)
        {
            return;
        }
        crossbowTime = Time.time;
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("CrossBowPull");
        _TrueGear.Play("CrossBowPull");
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Crossbow), "Net_Shoot")]
    private static void Crossbow_Net_Shoot_Postfix(Crossbow __instance )
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("Net_Shoot");
        if (__instance.owner.handedness == Handedness.Left)
        {
            Log.LogInfo("LeftHandCrossBowShoot");
            _TrueGear.Play("LeftHandCrossBowShoot");
        }
        else
        {
            Log.LogInfo("RightHandCrossBowShoot");
            _TrueGear.Play("RightHandCrossBowShoot");
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Prop), "OnPickUp")]
    private static void Prop_OnPickUp_Postfix(Prop __instance)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        if (__instance.name.Contains("Spear"))
        {
            if (isHandHaveSpear)
            {
                return;
            }
            isHandHaveSpear = true;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("OnPickUp");
        if (__instance.owner.handedness == Handedness.Left)
        {
            if (isLeftHandPotion)
            {
                Log.LogInfo("RightHandGrabItem");
                _TrueGear.Play("RightHandGrabItem");
            }
            if (__instance.name.Contains("Shield"))
            {
                isLeftHandShield = true;
            }
            else if (__instance.name.Contains("Potion") || __instance.name.Contains("potion"))
            {
                isLeftHandPotion = true;
            }
        }
        else
        {
            if (isRightHandPotion)
            {
                Log.LogInfo("LeftHandGrabItem");
                _TrueGear.Play("LeftHandGrabItem");
            }
            if (__instance.name.Contains("Shield"))
            {
                isRightHandShield = true;
            }
            else if (__instance.name.Contains("Potion") || __instance.name.Contains("potion"))
            {
                isRightHandPotion = true;
            }
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Fist), "Update")]
    private static void Fist_Update_Postfix(Fist __instance )
    {
        if (__instance.isSliding)
        {
            if (Time.time - slidingTime < 0.1f)
            {
                return;
            }
            slidingTime = Time.time;
            Log.LogInfo("----------------------------------------------");
            if (__instance.handedness == Handedness.Left)
            {
                Log.LogInfo("LeftHandSliding");
                _TrueGear.Play("LeftHandSliding");
            }
            else
            {
                Log.LogInfo("RightHandSliding");
                _TrueGear.Play("RightHandSliding");
            }
        }
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Prop), "Drop")]
    private static void Prop_Drop_Prefix(Prop __instance, PropRoot propRoot)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("Drop");
        isHandHaveSpear = false;
        if (propRoot.handedness == Handedness.Left)
        {
            isLeftHandShield = false;
            isLeftHandPotion = false;
            Log.LogInfo("LeftHandDropItem");
            Log.LogInfo("StopLeftHandStaffBeam");
            _TrueGear.StopLeftHandStaffBeam();
        }
        else
        {
            isRightHandShield = false;
            isRightHandPotion = false;
            Log.LogInfo("RightHandDropItem");
            Log.LogInfo("StopRightHandStaffBeam");
            _TrueGear.StopRightHandStaffBeam();
        }
    }


    [HarmonyPostfix, HarmonyPatch(typeof(AvatarPlayer), "OnDamaged")]
    private static void AvatarPlayer_OnDamaged_Postfix(AvatarPlayer __instance, float damage, float knockBackDist, Vector3 damagePosition, DamageType damageType)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("OnDamaged");
        var angle = GetEnemyDirection(__instance.transform, damagePosition);
        _TrueGear.PlayAngle("DefaultDamage",angle.Key,angle.Value);
    }


    [HarmonyPostfix, HarmonyPatch(typeof(WeaponStaff), "DisableBeam")]
    private static void WeaponStaff_DisableBeam_Postfix(WeaponStaff __instance)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("DisableBeam");
        if (__instance.owner.handedness == Handedness.Left)
        {
            Log.LogInfo("StopLeftHandStaffBeam");
            _TrueGear.StopLeftHandStaffBeam();
        }
        else
        {
            Log.LogInfo("StopRightHandStaffBeam");
            _TrueGear.StopRightHandStaffBeam();
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(WeaponStaff), "EnableBeam")]
    private static void WeaponStaff_EnableBeam_Postfix(WeaponStaff __instance)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("EnableBeam");
        if (__instance.owner.handedness == Handedness.Left)
        {
            Log.LogInfo("StartLeftHandStaffBeam");
            _TrueGear.StartLeftHandStaffBeam();
        }
        else
        {
            Log.LogInfo("StartRightHandStaffBeam");
            _TrueGear.StartRightHandStaffBeam();
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(WeaponStaff), "BeamAI")]
    private static void WeaponStaff_BeamAI_Postfix(WeaponStaff __instance)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("BeamAI");

        if (__instance.owner.handedness == Handedness.Left)
        {
            _TrueGear.StopLeftHandStaffBeam();
            Log.LogInfo("LeftHandStaffShoot");
            _TrueGear.Play("LeftHandStaffShoot");
        }
        else
        {
            _TrueGear.StopRightHandStaffBeam();
            Log.LogInfo("RightHandStaffShoot");
            _TrueGear.Play("RightHandStaffShoot");
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(WeaponStaff), "BeamPlayer")]
    private static void WeaponStaff_BeamPlayer_Postfix(WeaponStaff __instance)
    {
        if (!__instance.IsLocal)
        {
            return;
        }
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("BeamPlayer");
        if (__instance.owner.handedness == Handedness.Left)
        {
            _TrueGear.StopLeftHandStaffBeam();
            Log.LogInfo("LeftHandStaffShoot");
            _TrueGear.Play("LeftHandStaffShoot");
        }
        else
        {
            _TrueGear.StopRightHandStaffBeam();
            Log.LogInfo("RightHandStaffShoot");
            _TrueGear.Play("RightHandStaffShoot");
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(OpenVRInput), "PlayHaptics")]
    private static void OpenVRInput_PlayHaptics_Postfix(OpenVRInput __instance, Handedness handedness, float amplitude, float falloffSpeed)
    {
        if (amplitude == 0.3f || amplitude == 0.6f || amplitude == 1f)
        {
            return;
        }
        if (handedness == Handedness.Left)
        {
            if (Time.time - leftHanpticTime < 0.1f)
            {
                return;
            }
            leftHanpticTime = Time.time;
            Log.LogInfo("----------------------------------------------");
            Log.LogInfo("LeftHandHaptic");
            _TrueGear.Play("LeftHandHaptic");
        }
        else if (handedness == Handedness.Right)
        {
            if (Time.time - rightHanpticTime < 0.1f)
            {
                return;
            }
            rightHanpticTime = Time.time;
            Log.LogInfo("----------------------------------------------");
            Log.LogInfo("RightHandHaptic");
            _TrueGear.Play("RightHandHaptic");
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(AvatarPlayer), "OnLastChance")]
    private static void AvatarPlayer_OnLastChance_Postfix(AvatarPlayer __instance)
    {

        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("OnLastChance");
        _TrueGear.StartHeartBeat();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(AvatarPlayer), "OnLastChanceExpired")]
    private static void AvatarPlayer_OnLastChanceExpired_Postfix(AvatarPlayer __instance)
    {

        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("OnLastChanceExpired");
        _TrueGear.StopHeartBeat();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(AvatarPlayer), "OnLastChancePassed")]
    private static void AvatarPlayer_OnLastChancePassed_Postfix(AvatarPlayer __instance)
    {

        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("OnLastChancePassed");
        _TrueGear.StopHeartBeat();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Potion), "OnDrinkPotion")]
    private static void Potion_OnDrinkPotion_Postfix(Potion __instance)
    {
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("OnDrinkPotion");
        _TrueGear.Play("PlayerHealing");
    }

    [HarmonyPostfix, HarmonyPatch(typeof(AIPullAttack), "OnAttackStart")]
    private static void AIPullAttack_OnAttackStart_Postfix(AIPullAttack __instance, bool enableSurpriseAtack, float interruptTime, bool enableMuscleHit, bool disableHitAnims, int ID)
    {
        if (ID == 4)
        {
            Log.LogInfo("----------------------------------------------");
            Log.LogInfo("StartPullAttack");
            _TrueGear.StartPullAttack();
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(AIPullAttack), "StopPulling")]
    private static void AIPullAttack_StopPulling_Postfix(AIPullAttack __instance)
    {
        Log.LogInfo("----------------------------------------------");
        Log.LogInfo("StopPullAttack");
        _TrueGear.StopPullAttack();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(PropRoot), "PickUp")]
    private static void PropRoot_PickUp_Postfix(PropRoot __instance)
    {
        if (__instance.handedness == Handedness.Left)
        {
            Log.LogInfo("----------------------------------------------");
            Log.LogInfo("LeftHandGrabItem");
            _TrueGear.Play("LeftHandGrabItem");
        }
        else if(__instance.handedness == Handedness.Right)
        {
            Log.LogInfo("----------------------------------------------");
            Log.LogInfo("RightHandGrabItem");
            _TrueGear.Play("RightHandGrabItem");
        }
    }
}
