using System;
using Astra.Bridge;
using Astra.Sdk;
using BepInEx;
using UnityEngine;

namespace Astra.SlimeRancher
{
    /// <summary>
    /// Astra for Slime Rancher (Unity 2019.4, Mono, BepInEx 5).
    /// The Astra foundation already makes her work here: she follows the player through the game's
    /// colliders, is lit by its sun and hidden by its walls. This plugin tells her who the local
    /// player is (SceneContext.player -> vp_FPController), which camera is the first-person one
    /// (vp_FPCamera), and sends a couple of raw facts about the player for her animation set.
    /// Every game type is reached by name through Astra.Sdk.GameType: no game assembly is referenced.
    /// </summary>
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency(AstraSdk.Guid, AstraSdk.Dependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        // --- Game types and members, all verified against SlimeRancher_Data/Managed/Assembly-CSharp.dll ---
        static readonly GameType SceneContextType = GameType.Find("SceneContext");          // SRSingleton<SceneContext>
        static readonly GameType VpControllerType = GameType.Find("vp_FPController");        // vp_FPController : vp_CharacterController
        static readonly GameType VpCameraType = GameType.Find("vp_FPCamera");                // vp_FPCamera : vp_Component
        static readonly GameType PlayerStateType = GameType.Find("PlayerState");            // PlayerState : SRBehaviour

        static readonly Member<GameObject> ScenePlayer = SceneContextType.Member<GameObject>("player");
        static readonly Member<object> ScenePlayerState = SceneContextType.Member<object>("PlayerState");
        static readonly Member<CharacterController> Controller = VpControllerType.Member<CharacterController>("CharacterController");
        static readonly Member<bool> Grounded = VpControllerType.Member<bool>("Grounded");
        static readonly Member<bool> FirstPerson = VpControllerType.Member<bool>("m_IsFirstPerson");
        static readonly Member<Transform> ControllerTransform = VpControllerType.Member<Transform>("Transform");
        static readonly Member<Transform> CameraTransform = VpCameraType.Member<Transform>("Transform");
        static readonly Member<bool> InGadgetMode = PlayerStateType.Member<bool>("InGadgetMode");

        // Unity objects that are found once and re-found after a scene load (they get destroyed).
        static Component vpController;
        static Component vpCamera;
        static bool missingLogged;

        void Awake() => Setup();

        static void Setup()
        {
            var astra = AstraSdk.Register(MyPluginInfo.PLUGIN_GUID, "Slime Rancher");

            // Her size: as tall as 95% of the player, once the player's height is known
            // (PlayerInfo.Height below, from the CharacterController), else a fixed scale.
            astra.Defaults.MatchPlayerHeight = 0.95f;
            astra.Defaults.Scale = 1.2f;

            // Raw facts for her animation set (declared here so Astra can show them before the game runs).
            astra.DeclareParam("first_person", ParamType.Bool);
            astra.DeclareParam("gadget_mode", ParamType.Bool);

            // The camera she is drawn into: the game's first-person camera (vp_FPCamera).
            astra.UseCamera(() => CameraOf());

            // Who she accompanies: the local player, driven by vp_FPController (a CharacterController).
            astra.UsePlayer(cam =>
            {
                GameObject root = ScenePlayer.Get(SceneContext(), null);
                if (root == null) return null;                       // menu, loading screen: she stays put

                var body = Body();
                if (body != null)
                {
                    Bounds b = body.bounds;
                    Vector3 forward = cam != null ? cam.transform.forward : root.transform.forward;
                    forward.y = 0f;
                    return new PlayerInfo
                    {
                        Feet = new Vector3(b.center.x, b.min.y, b.center.z),
                        Forward = forward,
                        Root = root,
                        Grounded = Grounded.Get(vpController, true),
                        Height = b.size.y,
                    };
                }

                // Fallback: the player root itself, no height known.
                Vector3 f = cam != null ? cam.transform.forward : root.transform.forward;
                f.y = 0f;
                return new PlayerInfo
                {
                    Feet = root.transform.position,
                    Forward = f,
                    Root = root,
                    Grounded = true,
                    Height = 0f,
                };
            });

            astra.OnFrame(f =>
            {
                if (Body() == null && ScenePlayer.Get(SceneContext(), null) == null) return;
                f.Params.Set("first_person", FirstPerson.Get(vpController, false));
                object state = ScenePlayerState.Get(SceneContext(), null);
                f.Params.Set("gadget_mode", state != null && InGadgetMode.Get(state, false));
                LogMissingOnce();
            });
        }

        static object SceneContext()
        {
            // SceneContext : SRSingleton<SceneContext>, with the public static property Instance.
            return SceneContextType.Static<object>("Instance");
        }

        static CharacterController Body()
        {
            EnsureController();
            return vpController != null ? Controller.Get(vpController, null) : null;
        }

        static void EnsureController()
        {
            if (vpController != null) return;
            if (!VpControllerType.Exists) return;
            vpController = UnityEngine.Object.FindObjectOfType(VpControllerType.ClrType) as Component;
        }

        static Camera CameraOf()
        {
            if (vpCamera != null)
            {
                Transform t = CameraTransform.Get(vpCamera, null);
                if (t != null)
                {
                    Camera c = t.GetComponent<Camera>();
                    if (c != null) return c;
                }
            }
            vpCamera = null;
            if (VpCameraType.Exists)
                vpCamera = UnityEngine.Object.FindObjectOfType(VpCameraType.ClrType) as Component;
            if (vpCamera != null)
            {
                Transform t = CameraTransform.Get(vpCamera, null);
                if (t != null)
                {
                    Camera c = t.GetComponent<Camera>();
                    if (c != null) return c;
                }
            }
            return Camera.main;
        }

        static void LogMissingOnce()
        {
            if (missingLogged || GameType.Missing.Count == 0) return;
            missingLogged = true;
            Debug.LogWarning("Astra.SlimeRancher: game members not found: " + string.Join(", ", GameType.Missing));
        }
    }
}
