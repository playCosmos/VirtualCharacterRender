using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using VCR.Runtime.Application;
using VCR.Runtime.Character;
using VCR.Runtime.Environment;
using VCR.Runtime.Environment.Unity;
using VCR.Runtime.Output;
using VCR.Runtime.Rendering;
using VCR.Runtime.Scene;
using VCR.Runtime.Tracking;
using VCR.Runtime.UI;
using VCR.Runtime.ValidationFixtures;

namespace VCR.Editor.P1
{
    public static class P1RendererCoreValidation
    {
        [MenuItem("VCR/P1/Validate Renderer Core")]
        public static void Validate()
        {
            RunChecks();
        }

        public static bool RunChecks()
        {
            var failures = new List<string>();
            GameObject root = null;
            GameObject applicationRoot = null;

            var originalRunInBackground =
                Application.runInBackground;
            var originalVSync =
                QualitySettings.vSyncCount;
            var originalTargetFrameRate =
                Application.targetFrameRate;


            string configurationTestDirectory = null;

            try
            {
                root = new GameObject(
                    "VCR P1 Renderer Core Validation");
                // Assemble the fixture before any Awake-driven initialization.
                root.SetActive(false);

                Expect(
                    P1WorkspaceLogValidation.RunChecks(),
                    "UI Toolkit threaded log queue must stay bounded and correct across reset/clear",
                    failures);

                Expect(
                    P1WorkspaceLayoutValidation.RunChecks(),
                    "workspace layout snapshots must survive save/restore, corruption and schema migration",
                    failures);

                Expect(
                    P1EventRulesPersistenceValidation.RunChecks(),
                    "U1 event rule Save/Reload must round-trip runtime state and preserve unsaved edits on damaged files",
                    failures);

                var characterRoot =
                    new GameObject("Character");
                characterRoot.transform.SetParent(
                    root.transform,
                    false);
                var characterLoader =
                    characterRoot.AddComponent<
                        Vrm10CharacterLoader>();
                var serializedCharacterLoader =
                    new SerializedObject(characterLoader);
                var placementProperty =
                    serializedCharacterLoader.FindProperty(
                        "localEulerAngles");
                var placementEuler =
                    placementProperty != null
                        ? placementProperty.vector3Value
                        : Vector3.zero;

                Expect(
                    placementProperty != null &&
                    Math.Abs(placementEuler.x) < 0.0001f &&
                    Math.Abs(placementEuler.y - 180f) <
                        0.0001f &&
                    Math.Abs(placementEuler.z) < 0.0001f,
                    "default VRM placement must face the camera",
                    failures);

                var cameraObject =
                    new GameObject("Main Camera");
                cameraObject.transform.SetParent(
                    root.transform,
                    false);
                cameraObject.tag = "MainCamera";
                cameraObject.transform.localPosition =
                    new Vector3(2f, 3f, -5f);
                cameraObject.transform.localRotation =
                    Quaternion.Euler(10f, 20f, 30f);

                var camera =
                    cameraObject.AddComponent<Camera>();
                camera.fieldOfView = 60f;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = 500f;
                camera.clearFlags =
                    CameraClearFlags.Skybox;
                camera.backgroundColor =
                    new Color(0.2f, 0.3f, 0.4f, 1f);
                camera.allowHDR = true;
                camera.allowMSAA = false;

                var originalCameraPosition =
                    camera.transform.localPosition;
                var originalCameraRotation =
                    camera.transform.localRotation;
                var originalCameraFov =
                    camera.fieldOfView;
                var originalCameraNear =
                    camera.nearClipPlane;
                var originalCameraFar =
                    camera.farClipPlane;
                var originalCameraClearFlags =
                    camera.clearFlags;
                var originalCameraBackground =
                    camera.backgroundColor;
                var originalCameraHdr =
                    camera.allowHDR;
                var originalCameraMsaa =
                    camera.allowMSAA;

                var cameraController =
                    cameraObject.AddComponent<
                        PrimaryCameraController>();

                cameraController.Configure(
                    camera,
                    new SceneCameraSettings
                    {
                        LocalPosition =
                            new Vector3(0f, 1f, -2f),
                        LocalEulerAngles =
                            new Vector3(0f, 15f, 0f),
                        FieldOfView = 200f,
                        NearClipPlane = -1f,
                        FarClipPlane = 0f
                    });

                Expect(
                    Math.Abs(
                        cameraController.Settings.FieldOfView -
                        179f) <
                    0.0001f,
                    "camera FOV must clamp to 179 degrees maximum",
                    failures);

                Expect(
                    cameraController.Settings.NearClipPlane >=
                    0.001f,
                    "camera near clip must be positive",
                    failures);

                Expect(
                    cameraController.Settings.FarClipPlane >
                    cameraController.Settings.NearClipPlane,
                    "camera far clip must remain beyond near clip",
                    failures);

                cameraController.Configure(
                    camera,
                    new SceneCameraSettings
                    {
                        LocalPosition =
                            new Vector3(
                                float.NaN,
                                2f,
                                float.PositiveInfinity),
                        LocalEulerAngles =
                            new Vector3(
                                float.NaN,
                                30f,
                                float.NegativeInfinity),
                        FieldOfView =
                            float.NaN,
                        NearClipPlane =
                            float.PositiveInfinity,
                        FarClipPlane =
                            float.NaN
                    });

                var nonFiniteCameraSettings =
                    cameraController.Settings;

                Expect(
                    Math.Abs(
                        nonFiniteCameraSettings
                            .LocalPosition.x) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteCameraSettings
                            .LocalPosition.y -
                        2f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteCameraSettings
                            .LocalPosition.z +
                        3f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteCameraSettings
                            .LocalEulerAngles.x) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteCameraSettings
                            .LocalEulerAngles.y -
                        30f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteCameraSettings
                            .LocalEulerAngles.z) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteCameraSettings
                            .FieldOfView -
                        35f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteCameraSettings
                            .NearClipPlane -
                        0.05f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteCameraSettings
                            .FarClipPlane -
                        100f) <
                        0.0001f,
                    "camera settings must replace non-finite transform/projection values with finite defaults",
                    failures);

                var lightObject =
                    new GameObject(
                        "Main Directional Light");
                lightObject.transform.SetParent(
                    root.transform,
                    false);
                lightObject.transform.localRotation =
                    Quaternion.Euler(5f, 10f, 15f);

                var light =
                    lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.enabled = false;
                light.color = Color.red;
                light.intensity = 2.5f;
                light.shadows = LightShadows.Hard;

                var originalLightEnabled =
                    light.enabled;
                var originalLightRotation =
                    light.transform.localRotation;
                var originalLightColor =
                    light.color;
                var originalLightIntensity =
                    light.intensity;
                var originalLightShadows =
                    light.shadows;

                var lightController =
                    lightObject.AddComponent<
                        PrimaryLightController>();

                var lightSettings =
                    SceneLightSettings.DefaultDirectional;
                lightSettings.Intensity = -3f;
                lightController.Configure(
                    light,
                    lightSettings);

                Expect(
                    Math.Abs(
                        lightController.Settings.Intensity) <
                    0.0001f,
                    "light intensity must clamp to zero minimum",
                    failures);

                lightController.Configure(
                    light,
                    new SceneLightSettings
                    {
                        Enabled = true,
                        LocalEulerAngles =
                            new Vector3(
                                float.NaN,
                                25f,
                                float.PositiveInfinity),
                        Color =
                            new Color(
                                float.NaN,
                                0.25f,
                                float.NegativeInfinity,
                                float.NaN),
                        Intensity =
                            float.NaN,
                        Shadows =
                            (LightShadows)999
                    });

                var nonFiniteLightSettings =
                    lightController.Settings;

                Expect(
                    Math.Abs(
                        nonFiniteLightSettings
                            .LocalEulerAngles.x -
                        45f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteLightSettings
                            .LocalEulerAngles.y -
                        25f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteLightSettings
                            .LocalEulerAngles.z) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteLightSettings
                            .Color.r -
                        1f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteLightSettings
                            .Color.g -
                        0.25f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteLightSettings
                            .Color.b -
                        1f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteLightSettings
                            .Color.a -
                        1f) <
                        0.0001f &&
                    Math.Abs(
                        nonFiniteLightSettings
                            .Intensity -
                        1f) <
                        0.0001f &&
                    nonFiniteLightSettings
                        .Shadows ==
                        LightShadows.None,
                    "light settings must replace non-finite values and unsupported shadow modes with finite defaults",
                    failures);

                var render =
                    root.AddComponent<
                        DesktopRenderBootstrap>();

                render.SetCustomResolution(100, 100);
                Expect(
                    render.RequestedWidth == 320 &&
                    render.RequestedHeight == 240,
                    "custom resolution must clamp to 320x240 minimum",
                    failures);

                render.SetRenderScale(0.1f);
                Expect(
                    Math.Abs(
                        render.RenderScale - 0.5f) <
                    0.0001f,
                    "render scale must clamp to 0.5 minimum",
                    failures);

                render.SetRenderScale(3.0f);
                Expect(
                    Math.Abs(
                        render.RenderScale - 2.0f) <
                    0.0001f,
                    "render scale must clamp to 2.0 maximum",
                    failures);

                render.SetRenderScale(
                    float.NaN);

                Expect(
                    Math.Abs(
                        render.RenderScale -
                        1f) <
                    0.0001f,
                    "non-finite render scale must fall back to 1.0",
                    failures);

                render.Apply(
                    new RenderRuntimeSettings
                    {
                        ResolutionPreset =
                            (RenderResolutionPreset)999,
                        Width = 640,
                        Height = 480,
                        RenderScale =
                            float.PositiveInfinity,
                        TargetFrameRate =
                            1000,
                        UseVSync = false,
                        RunInBackground = true
                    });

                Expect(
                    render.ResolutionPreset ==
                        RenderResolutionPreset
                            .Recommended1080p &&
                    render.RequestedWidth ==
                        1920 &&
                    render.RequestedHeight ==
                        1080 &&
                    Math.Abs(
                        render.RenderScale -
                        1f) <
                        0.0001f &&
                    render.TargetFrameRate ==
                        120,
                    "render settings must sanitize non-finite scale and unsupported resolution preset before applying globals",
                    failures);

                render.SetFramePacing(
                    1,
                    vSync: false);
                Expect(
                    render.TargetFrameRate == 30,
                    "target frame rate must clamp to 30 FPS minimum",
                    failures);

                var environmentRoot =
                    new GameObject("Environment");
                environmentRoot.transform.SetParent(
                    root.transform,
                    false);

                var environment =
                    environmentRoot.AddComponent<
                        BasicEnvironmentRuntime>();
                environment.Configure(
                    "environment.p1.validation",
                    "default",
                    EnvironmentUpdatePolicy.Static,
                    EnvironmentSpaceMode.World);

                var outputAdapter =
                    root.AddComponent<
                        P1TestOverlayOutputAdapter>();

                var launchOptions =
                    ApplicationLaunchOptions.Parse(
                        new[]
                        {
                            "player",
                            "--vcr-config=/tmp/vcr-config.json",
                            "--vcr-vrm",
                            "/tmp/avatar.vrm",
                            "--flag"
                        });

                Expect(
                    launchOptions.GetOrDefault(
                        "vcr-config") ==
                    "/tmp/vcr-config.json" &&
                    launchOptions.GetOrDefault(
                        "vcr-vrm") ==
                    "/tmp/avatar.vrm" &&
                    launchOptions.TryGet(
                        "flag",
                        out var flagValue) &&
                    flagValue == string.Empty,
                    "application launch options must support equals, spaced values, and flag options",
                    failures);

                var scene =
                    root.AddComponent<
                        SingleCharacterSceneRuntime>();

                Expect(
                    scene.Initialize(),
                    "scene runtime must initialize from local renderer/character dependencies",
                    failures);

                Expect(
                    scene.State ==
                    SceneRuntimeState.Ready,
                    "empty initialized scene must be Ready",
                    failures);

                ValidateModelInterruptions(scene, characterLoader, failures);
                ValidateTrackingFreshness(failures);

                var healthySceneStatusNotifications = 0;
                Action<SceneRuntimeStatus>
                    throwingSceneStatusSubscriber =
                        _ =>
                            throw new InvalidOperationException(
                                "scene status subscriber failure");
                Action<SceneRuntimeStatus>
                    healthySceneStatusSubscriber =
                        _ =>
                            healthySceneStatusNotifications++;

                scene.StatusChanged +=
                    throwingSceneStatusSubscriber;
                scene.StatusChanged +=
                    healthySceneStatusSubscriber;

                var sceneSubscriberIsolated = false;

                try
                {
                    sceneSubscriberIsolated =
                        scene.Suspend() &&
                        scene.Resume();
                }
                catch
                {
                    sceneSubscriberIsolated = false;
                }

                scene.StatusChanged -=
                    throwingSceneStatusSubscriber;
                scene.StatusChanged -=
                    healthySceneStatusSubscriber;

                Expect(
                    sceneSubscriberIsolated &&
                    scene.State ==
                        SceneRuntimeState.Ready &&
                    healthySceneStatusNotifications >= 2,
                    "scene status subscriber exceptions must not abort suspend/resume state transitions or block healthy subscribers",
                    failures);

                var restoreCancelledLoadMethod =
                    typeof(
                        SingleCharacterSceneRuntime)
                        .GetMethod(
                            "RestoreStateAfterCancelledCharacterLoad",
                            BindingFlags.Instance |
                            BindingFlags.NonPublic);

                if (restoreCancelledLoadMethod == null)
                {
                    failures.Add(
                        "scene cancelled-load recovery validation could not resolve the recovery helper");
                }
                else
                {
                    SetPrivateField(
                        scene,
                        "_operationGeneration",
                        77);
                    SetPrivateField(
                        scene,
                        "_state",
                        SceneRuntimeState.LoadingCharacter);
                    SetPrivateField(
                        scene,
                        "_lastError",
                        "stale load error");

                    restoreCancelledLoadMethod.Invoke(
                        scene,
                        new object[]
                        {
                            77
                        });

                    Expect(
                        scene.State ==
                            SceneRuntimeState.Ready &&
                        string.IsNullOrEmpty(
                            scene.Status.LastError),
                        "matching cancelled character load must restore an idle Ready state when no character is active",
                        failures);

                    SetPrivateField(
                        scene,
                        "_operationGeneration",
                        78);
                    SetPrivateField(
                        scene,
                        "_state",
                        SceneRuntimeState.LoadingCharacter);

                    restoreCancelledLoadMethod.Invoke(
                        scene,
                        new object[]
                        {
                            77
                        });

                    Expect(
                        scene.State ==
                            SceneRuntimeState.LoadingCharacter,
                        "stale cancelled-load completion must not overwrite a newer operation generation",
                        failures);

                    SetPrivateField(
                        scene,
                        "_operationGeneration",
                        77);
                    SetPrivateField(
                        scene,
                        "_state",
                        SceneRuntimeState.Suspended);

                    restoreCancelledLoadMethod.Invoke(
                        scene,
                        new object[]
                        {
                            77
                        });

                    Expect(
                        scene.State ==
                            SceneRuntimeState.Suspended,
                        "cancelled-load recovery must not overwrite a newer Suspend/Unload lifecycle state",
                        failures);

                    SetPrivateField(
                        scene,
                        "_state",
                        SceneRuntimeState.Ready);
                    SetPrivateField(
                        scene,
                        "_operationGeneration",
                        0);
                    SetPrivateField(
                        scene,
                        "_lastError",
                        null);
                }

                Expect(
                    scene.TryCaptureRenderSettings(
                        out var capturedRenderSettings) &&
                    capturedRenderSettings.Width ==
                        render.RequestedWidth &&
                    capturedRenderSettings.Height ==
                        render.RequestedHeight &&
                    capturedRenderSettings.TargetFrameRate ==
                        render.TargetFrameRate,
                    "scene runtime must expose render-bootstrap availability together with the current render settings",
                    failures);

                var capabilityCreateCount = 0;
                var capabilityDisposeCount = 0;
                var capabilityThrowingDisposeCount = 0;
                var capabilityAfterThrowDisposeCount = 0;
                var capabilities =
                    scene.Capabilities;

                Expect(
                    capabilities != null,
                    "scene runtime must create a capability registry",
                    failures);

                if (capabilities != null)
                {
                    Expect(
                        capabilities.Register(
                            "p1.validation",
                            () =>
                            {
                                capabilityCreateCount++;
                                return new ProbeDisposable(
                                    () =>
                                        capabilityDisposeCount++);
                            }),
                        "capability registration must succeed",
                        failures);

                    Expect(
                        capabilityCreateCount == 0,
                        "capability registration must remain lazy",
                        failures);

                    Expect(
                        capabilities.Enable(
                            "p1.validation",
                            out var capabilityError) &&
                        string.IsNullOrEmpty(
                            capabilityError) &&
                        capabilityCreateCount == 1,
                        "capability enable must instantiate exactly once",
                        failures);

                    Expect(
                        capabilities.Register(
                            "p1.validation.throwing-dispose",
                            () =>
                                new ProbeDisposable(
                                    () =>
                                    {
                                        capabilityThrowingDisposeCount++;

                                        if (capabilityThrowingDisposeCount == 1)
                                        {
                                            throw new InvalidOperationException(
                                                "expected validation dispose failure");
                                        }
                                    })) &&
                        capabilities.Register(
                            "p1.validation.after-throw",
                            () =>
                                new ProbeDisposable(
                                    () =>
                                        capabilityAfterThrowDisposeCount++)),
                        "capability registry must accept disposal-isolation validation entries",
                        failures);

                    Expect(
                        capabilities.Enable(
                            "p1.validation.throwing-dispose",
                            out var throwingCapabilityError) &&
                        string.IsNullOrEmpty(
                            throwingCapabilityError) &&
                        capabilities.Enable(
                            "p1.validation.after-throw",
                            out var afterThrowCapabilityError) &&
                        string.IsNullOrEmpty(
                            afterThrowCapabilityError),
                        "disposal-isolation validation capabilities must enable successfully",
                        failures);
                }

                Expect(
                    ReferenceEquals(
                        scene.CameraController,
                        cameraController),
                    "scene runtime must resolve the primary camera adapter",
                    failures);

                // The UI Toolkit Inspector must change only the camera's FOV.
                // It must reject invalid input before the camera adapter's
                // sanitization could silently clamp it to another value.
                var beforeInspectorCamera = cameraController.Settings;
                var beforeInspectorLight = lightController.Settings;
                var beforeInspectorRender = scene.CaptureRenderSettings();
                scene.SetCameraFieldOfView(62.5f);
                Expect(
                    Math.Abs(cameraController.Settings.FieldOfView - 62.5f) < 0.0001f &&
                    Math.Abs(camera.fieldOfView - 62.5f) < 0.0001f &&
                    Math.Abs(cameraController.Settings.NearClipPlane -
                        beforeInspectorCamera.NearClipPlane) < 0.0001f &&
                    Math.Abs(cameraController.Settings.FarClipPlane -
                        beforeInspectorCamera.FarClipPlane) < 0.0001f &&
                    Math.Abs(lightController.Settings.Intensity -
                        beforeInspectorLight.Intensity) < 0.0001f &&
                    scene.CaptureRenderSettings().TargetFrameRate ==
                        beforeInspectorRender.TargetFrameRate,
                    "U1 camera FOV edit must apply without changing clips, lighting or render pacing",
                    failures);
                foreach (var invalidFov in new[] { float.NaN, float.PositiveInfinity, 0f, 180f })
                {
                    var rejected = false;
                    try
                    {
                        scene.SetCameraFieldOfView(invalidFov);
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        rejected = true;
                    }
                    Expect(rejected && Math.Abs(camera.fieldOfView - 62.5f) < 0.0001f,
                        "U1 camera FOV must reject nonfinite/out-of-range values without mutation",
                        failures);
                }
                scene.SetCameraFieldOfView(beforeInspectorCamera.FieldOfView);

                // Full camera Inspector edits are atomic. Invalid input must
                // not be sanitized into an unexpected change to live geometry.
                var fullCameraBaseline = cameraController.Settings;
                var fullCameraLightBaseline = lightController.Settings;
                var fullCameraRenderBaseline = scene.CaptureRenderSettings();
                var editedCamera = fullCameraBaseline;
                editedCamera.LocalPosition = new Vector3(0.25f, 1.8f, -2.7f);
                editedCamera.LocalEulerAngles = new Vector3(5f, 25f, -3f);
                editedCamera.FieldOfView = 44f;
                editedCamera.NearClipPlane = 0.08f;
                editedCamera.FarClipPlane = 155f;
                scene.SetPrimaryCameraSettings(editedCamera);
                Expect(
                    Approximately(camera.transform.localPosition, editedCamera.LocalPosition) &&
                    Approximately(camera.transform.localRotation,
                        Quaternion.Euler(editedCamera.LocalEulerAngles)) &&
                    Math.Abs(camera.fieldOfView - editedCamera.FieldOfView) < 0.0001f &&
                    Math.Abs(camera.nearClipPlane - editedCamera.NearClipPlane) < 0.0001f &&
                    Math.Abs(camera.farClipPlane - editedCamera.FarClipPlane) < 0.0001f &&
                    Math.Abs(lightController.Settings.Intensity -
                        fullCameraLightBaseline.Intensity) < 0.0001f &&
                    scene.CaptureRenderSettings().TargetFrameRate ==
                        fullCameraRenderBaseline.TargetFrameRate,
                    "U1 primary camera edit must apply pose, FOV and clips without replaying light or render settings",
                    failures);
                var invalidCameras = new List<SceneCameraSettings>();
                var invalidCamera = editedCamera;
                invalidCamera.LocalPosition.x = float.NaN;
                invalidCameras.Add(invalidCamera);
                invalidCamera = editedCamera;
                invalidCamera.LocalEulerAngles.y = float.PositiveInfinity;
                invalidCameras.Add(invalidCamera);
                invalidCamera = editedCamera;
                invalidCamera.FieldOfView = 180f;
                invalidCameras.Add(invalidCamera);
                invalidCamera = editedCamera;
                invalidCamera.NearClipPlane = 0f;
                invalidCameras.Add(invalidCamera);
                invalidCamera = editedCamera;
                invalidCamera.FarClipPlane = editedCamera.NearClipPlane;
                invalidCameras.Add(invalidCamera);
                invalidCamera = editedCamera;
                invalidCamera.FarClipPlane = float.NegativeInfinity;
                invalidCameras.Add(invalidCamera);
                foreach (var invalidCameraEdit in invalidCameras)
                {
                    var rejected = false;
                    try
                    {
                        scene.SetPrimaryCameraSettings(invalidCameraEdit);
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        rejected = true;
                    }
                    Expect(
                        rejected &&
                        Approximately(camera.transform.localPosition, editedCamera.LocalPosition) &&
                        Math.Abs(camera.fieldOfView - editedCamera.FieldOfView) < 0.0001f &&
                        Math.Abs(camera.nearClipPlane - editedCamera.NearClipPlane) < 0.0001f &&
                        Math.Abs(camera.farClipPlane - editedCamera.FarClipPlane) < 0.0001f,
                        "U1 primary camera must reject invalid snapshots without partial mutation",
                        failures);
                }
                scene.SetPrimaryCameraSettings(fullCameraBaseline);

                // Light edits must not replay camera, render or environment state.
                var originalLight = lightController.Settings;
                var originalCamera = cameraController.Settings;
                var originalRender = scene.CaptureRenderSettings();
                var inspectorLightRotation = lightController.TargetLight.transform.localRotation;
                scene.SetPrimaryLightSettings(false, 2.5f);
                Expect(
                    !lightController.Settings.Enabled &&
                    !lightController.TargetLight.enabled &&
                    Math.Abs(lightController.Settings.Intensity - 2.5f) < 0.0001f &&
                    Math.Abs(lightController.TargetLight.intensity - 2.5f) < 0.0001f &&
                    Approximately(lightController.Settings.Color, originalLight.Color) &&
                    lightController.Settings.Shadows == originalLight.Shadows &&
                    Approximately(lightController.TargetLight.transform.localRotation,
                        inspectorLightRotation) &&
                    Math.Abs(cameraController.Settings.FieldOfView -
                        originalCamera.FieldOfView) < 0.0001f &&
                    scene.CaptureRenderSettings().TargetFrameRate ==
                        originalRender.TargetFrameRate,
                    "U1 primary light editing must change only enable/intensity",
                    failures);
                foreach (var invalidIntensity in new[]
                    { float.NaN, float.PositiveInfinity, -0.01f, 20.01f })
                {
                    var rejected = false;
                    try
                    {
                        scene.SetPrimaryLightSettings(true, invalidIntensity);
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        rejected = true;
                    }
                    Expect(
                        rejected && !lightController.TargetLight.enabled &&
                        Math.Abs(lightController.TargetLight.intensity - 2.5f) < 0.0001f,
                        "U1 primary light intensity must reject invalid values without mutation",
                        failures);
                }
                scene.SetPrimaryLightSettings(true, 0f);
                Expect(lightController.TargetLight.enabled &&
                    Math.Abs(lightController.TargetLight.intensity) < 0.0001f,
                    "U1 primary light must support enabled zero-intensity state",
                    failures);
                scene.SetPrimaryLightSettings(originalLight.Enabled, originalLight.Intensity);

                // U1 full primary-light editing must apply a complete snapshot,
                // preserve unrelated scene state and reject every invalid value
                // before the PrimaryLightController can silently sanitize it.
                var lightEditorBaseline = lightController.Settings;
                var lightEditorCameraBaseline = cameraController.Settings;
                var lightEditorRenderBaseline = scene.CaptureRenderSettings();
                var lightEditorNext = lightEditorBaseline;
                lightEditorNext.Enabled = false;
                lightEditorNext.Intensity = 3.25f;
                lightEditorNext.LocalEulerAngles = new Vector3(20f, -25f, 7f);
                lightEditorNext.Color = new Color(0.25f, 0.5f, 0.75f, 0.8f);
                lightEditorNext.Shadows = LightShadows.Soft;
                scene.SetPrimaryLightConfiguration(lightEditorNext);
                Expect(
                    !light.enabled &&
                    Math.Abs(light.intensity - lightEditorNext.Intensity) < 0.0001f &&
                    Approximately(light.transform.localRotation,
                        Quaternion.Euler(lightEditorNext.LocalEulerAngles)) &&
                    Approximately(light.color, lightEditorNext.Color) &&
                    light.shadows == lightEditorNext.Shadows &&
                    Math.Abs(cameraController.Settings.FieldOfView -
                        lightEditorCameraBaseline.FieldOfView) < 0.0001f &&
                    scene.CaptureRenderSettings().TargetFrameRate ==
                        lightEditorRenderBaseline.TargetFrameRate,
                    "U1 full light edit must apply rotation, RGBA and shadows without changing camera/render",
                    failures);
                var lightEditorInvalid = new List<SceneLightSettings>();
                var lightEditorCandidate = lightEditorNext;
                lightEditorCandidate.LocalEulerAngles.y = float.NaN;
                lightEditorInvalid.Add(lightEditorCandidate);
                lightEditorCandidate = lightEditorNext;
                lightEditorCandidate.Color.r = float.PositiveInfinity;
                lightEditorInvalid.Add(lightEditorCandidate);
                lightEditorCandidate = lightEditorNext;
                lightEditorCandidate.Color.g = -0.01f;
                lightEditorInvalid.Add(lightEditorCandidate);
                lightEditorCandidate = lightEditorNext;
                lightEditorCandidate.Color.a = 1.01f;
                lightEditorInvalid.Add(lightEditorCandidate);
                lightEditorCandidate = lightEditorNext;
                lightEditorCandidate.Intensity = 20.01f;
                lightEditorInvalid.Add(lightEditorCandidate);
                lightEditorCandidate = lightEditorNext;
                lightEditorCandidate.Shadows = (LightShadows)999;
                lightEditorInvalid.Add(lightEditorCandidate);
                foreach (var invalidLightSnapshot in lightEditorInvalid)
                {
                    var lightRejected = false;
                    try
                    {
                        scene.SetPrimaryLightConfiguration(invalidLightSnapshot);
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        lightRejected = true;
                    }
                    Expect(
                        lightRejected &&
                        !light.enabled &&
                        Math.Abs(light.intensity - 3.25f) < 0.0001f &&
                        Approximately(light.color, lightEditorNext.Color) &&
                        Approximately(light.transform.localRotation,
                            Quaternion.Euler(lightEditorNext.LocalEulerAngles)) &&
                        light.shadows == LightShadows.Soft,
                        "U1 primary-light invalid snapshot must not cause partial mutation",
                        failures);
                }
                scene.SetPrimaryLightConfiguration(lightEditorBaseline);

                // The UI Toolkit Inspector must not carry a previous Camera or
                // Light target's unsaved values when an adapter is retargeted
                // without replacing the adapter component itself.
                var inspectorProbeObject = new GameObject("P1 Inspector Rebinding Probe");
                inspectorProbeObject.SetActive(false);
                inspectorProbeObject.transform.SetParent(root.transform, false);
                var inspectorProbe = inspectorProbeObject.AddComponent<WorkspaceToolkitShell>();
                SetPrivateField(inspectorProbe, "sceneRuntime", scene);
                var usesDockTabs = typeof(WorkspaceToolkitShell).GetMethod(
                    "UsesDockTabs", BindingFlags.Static | BindingFlags.NonPublic);
                Expect(usesDockTabs != null,
                    "U1 must define the same dock-tab presentation rule for Build and reorder",
                    failures);
                if (usesDockTabs != null)
                    Expect(
                        !(bool)usesDockTabs.Invoke(null, new object[] { false, false, false }) &&
                        (bool)usesDockTabs.Invoke(null, new object[] { true, false, false }) &&
                        (bool)usesDockTabs.Invoke(null, new object[] { false, true, false }) &&
                        (bool)usesDockTabs.Invoke(null, new object[] { false, false, true }),
                        "U1 panel reorder must refresh auto-tab strips at compact height/narrow width",
                        failures);
                // The native P1 release artifact must use IL2CPP; only
                // development Mono builds are valid diagnostic smoke inputs.
                Expect(
                    P1PlayerBuildMenu.AllowsPlayerBackend(
                        BuildTarget.StandaloneWindows64, true,
                        ScriptingImplementation.Mono2x) &&
                    P1PlayerBuildMenu.AllowsPlayerBackend(
                        BuildTarget.StandaloneWindows64, false,
                        ScriptingImplementation.IL2CPP) &&
                    !P1PlayerBuildMenu.AllowsPlayerBackend(
                        BuildTarget.StandaloneWindows64, false,
                        ScriptingImplementation.Mono2x) &&
                    typeof(P1BatchValidation).GetMethod("BuildWindowsIl2CppAndExit",
                        BindingFlags.Public | BindingFlags.Static) != null,
                    "P1 must reject Mono Windows release builds and expose IL2CPP batch entry",
                    failures);
                // Narrow right docks share 260px among three tabs and
                // independent drag handles. Stable IDs remain unchanged, but
                // captions must be short enough to identify every tab.
                var dockTabCaption = typeof(WorkspaceToolkitShell).GetMethod(
                    "DockTabCaption", BindingFlags.Static | BindingFlags.NonPublic);
                Expect(dockTabCaption != null,
                    "U1 must expose compact right-dock captions", failures);
                if (dockTabCaption != null)
                {
                    string Caption(string dock, string id, int count) =>
                        (string)dockTabCaption.Invoke(null, new object[] { dock, id, count });
                    Expect(
                        Caption("right", WorkspacePanelCatalog.Inspector, 3) == "Inspect" &&
                        Caption("right", WorkspacePanelCatalog.Materials, 3) == "materials" &&
                        Caption("right", WorkspacePanelCatalog.Capabilities, 3) == "Modules" &&
                        Caption("right", WorkspacePanelCatalog.Inspector, 2) == "inspector" &&
                        Caption("left", WorkspacePanelCatalog.Scenes, 3) == "scenes",
                        "U1 right-dock captions must be compact only with 3+ tabs",
                        failures);
                }
                // Selected dock tabs must show a persistent visual state.
                // Focus alone cannot distinguish a tab reached through feature
                // search, restored layout, or a mouse click elsewhere.
                var dockTabVisual = typeof(WorkspaceToolkitShell).GetMethod(
                    "SetDockTabSelectedVisual",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Expect(dockTabVisual != null,
                    "U1 dock tabs must visibly distinguish their selected state",
                    failures);
                if (dockTabVisual != null)
                {
                    var visualProbeTab = new Button();
                    dockTabVisual.Invoke(null, new object[] { visualProbeTab, false });
                    var inactiveTint = visualProbeTab.style.backgroundColor.value;
                    dockTabVisual.Invoke(null, new object[] { visualProbeTab, true });
                    var activeTint = visualProbeTab.style.backgroundColor.value;
                    Expect(!activeTint.Equals(inactiveTint) && activeTint.a > 0.99f,
                        "U1 dock tab active indicator must be opaque and distinct",
                        failures);
                }
                // IME candidate arrows/Enter/Esc must remain with the text
                // editor while it reports an active composition. This pure
                // guard contract does not simulate a physical Korean IME.
                var imeGuard = typeof(WorkspaceToolkitShell).GetMethod(
                    "IsWorkspaceSearchImeComposing",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Expect(imeGuard != null, "U1 feature search must expose an IME guard",
                    failures);
                if (imeGuard != null)
                    Expect(
                        !(bool)imeGuard.Invoke(null, new object[] { null }) &&
                        !(bool)imeGuard.Invoke(null, new object[] { "" }) &&
                        (bool)imeGuard.Invoke(null, new object[] { "ㅎ" }) &&
                        (bool)imeGuard.Invoke(null, new object[] { "한" }),
                        "U1 feature search must defer shortcuts during active IME composition",
                        failures);
                // UI Toolkit may dispatch the Enter which confirms a Korean
                // IME candidate after compositionString has already cleared.
                // One frame of grace avoids navigating on that same key.
                var imeCommitGuard = typeof(WorkspaceToolkitShell).GetMethod(
                    "IsWorkspaceSearchImeProtected",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Expect(imeCommitGuard != null,
                    "U1 feature search must guard the IME commit frame", failures);
                if (imeCommitGuard != null)
                {
                    bool Deferred(string composition, int frame, int lastFrame) =>
                        (bool)imeCommitGuard.Invoke(null,
                            new object[] { composition, frame, lastFrame });
                    Expect(
                        Deferred("ㅎ", 100, -1) &&
                        Deferred("한", 100, 100) &&
                        Deferred("", 100, 100) &&
                        Deferred("", 101, 100) &&
                        !Deferred("", 102, 100) &&
                        !Deferred("", 100, -1) &&
                        !Deferred("", 99, 100),
                        "U1 IME guard must cover commit Enter but release later navigation",
                        failures);
                }
                // Search-only panel/visibility overrides must never supersede
                // the saved layout after an explicit workspace command.
                var tempTabsField = typeof(WorkspaceToolkitShell).GetField(
                    "_featureTemporaryTabs", BindingFlags.Instance | BindingFlags.NonPublic);
                var discardSearch = typeof(WorkspaceToolkitShell).GetMethod(
                    "DiscardTransientFeatureSearchNavigation",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var leftVisibleField = typeof(WorkspaceToolkitShell).GetField(
                    "_leftVisible", BindingFlags.Instance | BindingFlags.NonPublic);
                var rightVisibleField = typeof(WorkspaceToolkitShell).GetField(
                    "_rightVisible", BindingFlags.Instance | BindingFlags.NonPublic);
                var bottomVisibleField = typeof(WorkspaceToolkitShell).GetField(
                    "_bottomVisible", BindingFlags.Instance | BindingFlags.NonPublic);
                Expect(tempTabsField != null && discardSearch != null &&
                    leftVisibleField != null && rightVisibleField != null &&
                    bottomVisibleField != null,
                    "U1 must discard search-only panel visibility/tab overrides", failures);
                if (tempTabsField != null && discardSearch != null &&
                    leftVisibleField != null && rightVisibleField != null &&
                    bottomVisibleField != null)
                {
                    var tempTabs = tempTabsField.GetValue(inspectorProbe)
                        as Dictionary<string, string>;
                    var savedLeft = PlayerPrefs.GetInt("VCR.UI.Workspace.LeftVisible.v1", 1) != 0;
                    var savedRight = PlayerPrefs.GetInt("VCR.UI.Workspace.RightVisible.v1", 1) != 0;
                    var savedBottom = PlayerPrefs.GetInt("VCR.UI.Workspace.BottomVisible.v1", 1) != 0;
                    Expect(tempTabs != null, "U1 search override dictionary must exist", failures);
                    if (tempTabs != null)
                    {
                        tempTabs["left"] = "vcr-panel-scenes";
                        tempTabs["right"] = "vcr-panel-materials";
                        SetPrivateField(inspectorProbe, "_leftVisible", !savedLeft);
                        SetPrivateField(inspectorProbe, "_rightVisible", !savedRight);
                        SetPrivateField(inspectorProbe, "_bottomVisible", !savedBottom);
                        discardSearch.Invoke(inspectorProbe, null);
                        Expect(tempTabs.Count == 0 &&
                            (bool)leftVisibleField.GetValue(inspectorProbe) == savedLeft &&
                            (bool)rightVisibleField.GetValue(inspectorProbe) == savedRight &&
                            (bool)bottomVisibleField.GetValue(inspectorProbe) == savedBottom,
                            "U1 discarded search navigation must restore saved dock visibility",
                            failures);
                    }
                }
                var inspectorPositionField = new Vector3Field();
                var inspectorRotationField = new Vector3Field();
                var inspectorFovField = new FloatField();
                var inspectorNearField = new FloatField();
                var inspectorFarField = new FloatField();
                var inspectorLightEnabledField = new Toggle();
                var inspectorLightIntensityField = new FloatField();
                var inspectorLightRotationField = new Vector3Field();
                var inspectorLightRgbField = new Vector3Field();
                var inspectorLightAlphaField = new FloatField();
                var inspectorLightShadowsField = new DropdownField
                {
                    choices = new List<string> { "None", "Hard", "Soft" }
                };
                SetPrivateField(inspectorProbe, "_cameraPositionInput", inspectorPositionField);
                SetPrivateField(inspectorProbe, "_cameraRotationInput", inspectorRotationField);
                SetPrivateField(inspectorProbe, "_cameraFieldOfViewInput", inspectorFovField);
                SetPrivateField(inspectorProbe, "_cameraNearClipInput", inspectorNearField);
                SetPrivateField(inspectorProbe, "_cameraFarClipInput", inspectorFarField);
                SetPrivateField(inspectorProbe, "_primaryLightEnabledInput", inspectorLightEnabledField);
                SetPrivateField(inspectorProbe, "_primaryLightIntensityInput", inspectorLightIntensityField);
                SetPrivateField(inspectorProbe, "_primaryLightRotationInput", inspectorLightRotationField);
                SetPrivateField(inspectorProbe, "_primaryLightRgbInput", inspectorLightRgbField);
                SetPrivateField(inspectorProbe, "_primaryLightAlphaInput", inspectorLightAlphaField);
                SetPrivateField(inspectorProbe, "_primaryLightShadowsInput", inspectorLightShadowsField);
                var inspectorProbeFeedback = new Label();
                SetPrivateField(inspectorProbe, "_inspectorFeedback", inspectorProbeFeedback);

                var syncCameraInspector = typeof(WorkspaceToolkitShell).GetMethod(
                    "SynchronizeCameraInspectorInputs",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var syncLightInspector = typeof(WorkspaceToolkitShell).GetMethod(
                    "SynchronizePrimaryLightInputs",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var applyCameraInspector = typeof(WorkspaceToolkitShell).GetMethod(
                    "ApplySceneViewFromInspector",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var applyLightInspector = typeof(WorkspaceToolkitShell).GetMethod(
                    "ApplyPrimaryLightFromInspector",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var discardCameraInspector = typeof(WorkspaceToolkitShell).GetMethod(
                    "RevertCameraInspectorDraft",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var discardLightInspector = typeof(WorkspaceToolkitShell).GetMethod(
                    "RevertLightInspectorDraft",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Expect(syncCameraInspector != null && syncLightInspector != null &&
                    applyCameraInspector != null && applyLightInspector != null &&
                    discardCameraInspector != null && discardLightInspector != null,
                    "U1 Inspector must expose sync, guarded Apply and Discard actions",
                    failures);
                if (syncCameraInspector != null && syncLightInspector != null &&
                    applyCameraInspector != null && applyLightInspector != null &&
                    discardCameraInspector != null && discardLightInspector != null)
                {
                    syncCameraInspector.Invoke(inspectorProbe, null);
                    syncLightInspector.Invoke(inspectorProbe, null);
                    var originalInspectorCamera = cameraController.Settings;
                    var originalInspectorLight = lightController.Settings;
                    inspectorFovField.SetValueWithoutNotify(111f);
                    inspectorLightIntensityField.SetValueWithoutNotify(11f);
                    syncCameraInspector.Invoke(inspectorProbe, null);
                    syncLightInspector.Invoke(inspectorProbe, null);
                    Expect(
                        Math.Abs(inspectorFovField.value - 111f) < 0.0001f &&
                        Math.Abs(inspectorLightIntensityField.value - 11f) < 0.0001f,
                        "U1 Inspector must retain uncommitted drafts for unchanged target objects",
                        failures);

                    // Saving the runtime snapshot to a real versioned JSON file
                    // must never serialize pending UI Toolkit Inspector edits.
                    // Neither saving nor reading the file may apply the draft.
                    var inspectorDraftPath = Path.Combine(
                        Path.GetTempPath(),
                        "vcr-p1-inspector-draft-" + Guid.NewGuid().ToString("N") + ".json");
                    try
                    {
                        var inspectorDraftStore =
                            new RuntimeConfigurationStore(inspectorDraftPath);
                        var inspectorLiveBeforeSave = scene.CaptureConfiguration();
                        var inspectorDraftSaved = inspectorDraftStore.TrySave(
                            inspectorLiveBeforeSave, out var inspectorDraftSaveError);
                        var inspectorDiskValues = SceneRuntimeConfiguration.Default;
                        string inspectorDraftLoadError = null;
                        var inspectorDraftLoaded = inspectorDraftSaved &&
                            inspectorDraftStore.TryLoad(
                                out inspectorDiskValues, out inspectorDraftLoadError);
                        Expect(
                            inspectorDraftSaved && inspectorDraftLoaded &&
                            string.IsNullOrEmpty(inspectorDraftSaveError) &&
                            string.IsNullOrEmpty(inspectorDraftLoadError) &&
                            Math.Abs(inspectorDiskValues.Camera.FieldOfView -
                                inspectorLiveBeforeSave.Camera.FieldOfView) < 0.0001f &&
                            Math.Abs(inspectorDiskValues.Light.Intensity -
                                inspectorLiveBeforeSave.Light.Intensity) < 0.0001f &&
                            Math.Abs(inspectorDiskValues.Camera.FieldOfView - 111f) > 0.01f &&
                            Math.Abs(inspectorDiskValues.Light.Intensity - 11f) > 0.01f &&
                            Math.Abs(inspectorFovField.value - 111f) < 0.0001f &&
                            Math.Abs(inspectorLightIntensityField.value - 11f) < 0.0001f,
                            "U1 pending camera/light Inspector drafts must not leak into saved configuration or mutate during save",
                            failures);
                    }
                    finally
                    {
                        if (File.Exists(inspectorDraftPath))
                            File.Delete(inspectorDraftPath);
                        if (File.Exists(inspectorDraftPath + ".bak"))
                            File.Delete(inspectorDraftPath + ".bak");
                    }

                    // Reload on the same scene/controllers must override
                    // unsaved text even when object identity did not change.
                    var configReloadReadback = typeof(WorkspaceToolkitShell).GetMethod(
                        "RefreshWorkspaceInspectorAfterConfigurationReload",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    Expect(configReloadReadback != null,
                        "U1 configuration Reload must expose Inspector draft invalidation",
                        failures);
                    if (configReloadReadback != null)
                    {
                        configReloadReadback.Invoke(inspectorProbe, null);
                        Expect(
                            Math.Abs(inspectorFovField.value -
                                originalInspectorCamera.FieldOfView) < 0.0001f &&
                            Math.Abs(inspectorLightIntensityField.value -
                                originalInspectorLight.Intensity) < 0.0001f &&
                            Math.Abs(camera.fieldOfView -
                                originalInspectorCamera.FieldOfView) < 0.0001f &&
                            Math.Abs(light.intensity -
                                originalInspectorLight.Intensity) < 0.0001f,
                            "U1 configuration Reload must reset both Inspector drafts to live values without mutation",
                            failures);
                        inspectorFovField.SetValueWithoutNotify(111f);
                        inspectorLightIntensityField.SetValueWithoutNotify(11f);
                    }

                    // Discarding a camera draft must read the current camera,
                    // without applying any scene changes or losing a light draft.
                    discardCameraInspector.Invoke(inspectorProbe, null);
                    Expect(
                        Math.Abs(inspectorFovField.value -
                            originalInspectorCamera.FieldOfView) < 0.0001f &&
                        Math.Abs(camera.fieldOfView -
                            originalInspectorCamera.FieldOfView) < 0.0001f &&
                        Math.Abs(inspectorLightIntensityField.value - 11f) < 0.0001f &&
                        inspectorProbeFeedback.text.Contains("discarded"),
                        "U1 Discard camera edits must refresh only camera fields without scene mutation",
                        failures);
                    inspectorFovField.SetValueWithoutNotify(111f);
                    discardLightInspector.Invoke(inspectorProbe, null);
                    Expect(
                        Math.Abs(inspectorLightIntensityField.value -
                            originalInspectorLight.Intensity) < 0.0001f &&
                        Math.Abs(light.intensity -
                            originalInspectorLight.Intensity) < 0.0001f &&
                        Math.Abs(inspectorFovField.value - 111f) < 0.0001f &&
                        inspectorProbeFeedback.text.Contains("discarded"),
                        "U1 Discard light edits must refresh only light fields without scene mutation",
                        failures);
                    inspectorLightIntensityField.SetValueWithoutNotify(11f);

                    var alternateCameraObject = new GameObject("Alternate P1 camera");
                    alternateCameraObject.SetActive(false);
                    alternateCameraObject.transform.SetParent(root.transform, false);
                    var alternateCamera = alternateCameraObject.AddComponent<Camera>();
                    var alternateCameraSettings = originalInspectorCamera;
                    alternateCameraSettings.FieldOfView = 67f;
                    alternateCameraSettings.LocalPosition = new Vector3(2f, 1f, -4f);
                    cameraController.Configure(alternateCamera, alternateCameraSettings);
                    // Simulate a click before the periodic Inspector refresh.
                    applyCameraInspector.Invoke(inspectorProbe, null);
                    Expect(
                        ReferenceEquals(GetPrivateField<Camera>(
                            inspectorProbe, "_cameraDraftTarget"), alternateCamera) &&
                        Math.Abs(alternateCamera.fieldOfView - 67f) < 0.0001f &&
                        Math.Abs(inspectorFovField.value - 67f) < 0.0001f &&
                        Approximately(inspectorPositionField.value,
                            alternateCameraSettings.LocalPosition) &&
                        inspectorProbeFeedback.text.Contains("changed"),
                        "U1 camera Apply must refuse stale edits on an unrefreshed retarget",
                        failures);
                    // With the same target, the newly reviewed input may apply.
                    inspectorFovField.SetValueWithoutNotify(69f);
                    applyCameraInspector.Invoke(inspectorProbe, null);
                    Expect(Math.Abs(alternateCamera.fieldOfView - 69f) < 0.0001f,
                        "U1 camera Apply must work after target refresh and review",
                        failures);
                    cameraController.Configure(camera, originalInspectorCamera);

                    var alternateLightObject = new GameObject("Alternate P1 light");
                    alternateLightObject.SetActive(false);
                    alternateLightObject.transform.SetParent(root.transform, false);
                    var alternateLight = alternateLightObject.AddComponent<Light>();
                    var alternateLightSettings = originalInspectorLight;
                    alternateLightSettings.Intensity = 4.75f;
                    alternateLightSettings.Shadows = LightShadows.Hard;
                    lightController.Configure(alternateLight, alternateLightSettings);
                    // Direct Apply before periodic refresh must be a no-op.
                    applyLightInspector.Invoke(inspectorProbe, null);
                    Expect(
                        ReferenceEquals(GetPrivateField<Light>(
                            inspectorProbe, "_primaryLightDraftTarget"), alternateLight) &&
                        Math.Abs(alternateLight.intensity - 4.75f) < 0.0001f &&
                        Math.Abs(inspectorLightIntensityField.value - 4.75f) < 0.0001f &&
                        inspectorLightShadowsField.value == "Hard" &&
                        inspectorProbeFeedback.text.Contains("changed"),
                        "U1 light Apply must refuse stale edits on an unrefreshed retarget",
                        failures);
                    inspectorLightIntensityField.SetValueWithoutNotify(6f);
                    applyLightInspector.Invoke(inspectorProbe, null);
                    Expect(Math.Abs(alternateLight.intensity - 6f) < 0.0001f,
                        "U1 light Apply must work after target refresh and review",
                        failures);
                    lightController.Configure(light, originalInspectorLight);
                }
                UnityEngine.Object.DestroyImmediate(inspectorProbeObject);

                Expect(
                    ReferenceEquals(
                        scene.LightController,
                        lightController),
                    "scene runtime must resolve the primary light adapter",
                    failures);

                Expect(
                    scene.HasOverlayOutput &&
                    ReferenceEquals(
                        GetPrivateField<
                            IOverlayOutputAdapter>(
                                scene,
                                "_overlayOutput"),
                        outputAdapter),
                    "scene runtime must resolve the overlay output adapter",
                    failures);

                Expect(
                    ReferenceEquals(
                        scene.EnvironmentRuntime,
                        environment),
                    "scene runtime must resolve the environment runtime",
                    failures);

                var configuration =
                    SceneRuntimeConfiguration.Default;
                configuration.Rendering.ResolutionPreset =
                    RenderResolutionPreset.Custom;
                configuration.Rendering.Width = 800;
                configuration.Rendering.Height = 600;
                configuration.Rendering.RenderScale = 0.75f;
                configuration.Rendering.TargetFrameRate = 75;
                configuration.Rendering.UseVSync = true;
                configuration.Rendering.RunInBackground = false;
                configuration.Camera =
                    new SceneCameraSettings
                    {
                        LocalPosition =
                            new Vector3(0.2f, 1.5f, -2.5f),
                        LocalEulerAngles =
                            new Vector3(5f, 25f, 0f),
                        FieldOfView = 50f,
                        NearClipPlane = 0.1f,
                        FarClipPlane = 200f
                    };
                configuration.Light =
                    SceneLightSettings.DefaultDirectional;
                configuration.Light.Intensity = 0.6f;
                configuration.Overlay =
                    new OverlayOutputConfiguration
                    {
                        Transparent = true,
                        Topmost = true,
                        ClickThrough = false
                    };
                configuration.EnvironmentStateId =
                    "configured";

                var beforeSceneConfigApplyCount = outputAdapter.ApplyCount;
                scene.ApplyConfiguration(
                    configuration);

                var captured =
                    scene.CaptureConfiguration();

                Expect(
                    captured.Rendering.ResolutionPreset ==
                    RenderResolutionPreset.Custom &&
                    captured.Rendering.Width == 800 &&
                    captured.Rendering.Height == 600 &&
                    Math.Abs(
                        captured.Rendering.RenderScale -
                        0.75f) <
                    0.0001f &&
                    captured.Rendering.TargetFrameRate == 75 &&
                    captured.Rendering.UseVSync &&
                    !captured.Rendering.RunInBackground,
                    "scene configuration must round-trip rendering settings",
                    failures);

                Expect(
                    Math.Abs(
                        captured.Camera.FieldOfView -
                        50f) <
                    0.0001f &&
                    Approximately(
                        captured.Camera.LocalPosition,
                        configuration.Camera.LocalPosition),
                    "scene configuration must round-trip camera settings",
                    failures);

                Expect(
                    Math.Abs(
                        captured.Light.Intensity -
                        0.6f) <
                    0.0001f,
                    "scene configuration must round-trip light settings",
                    failures);

                Expect(
                    captured.EnvironmentStateId ==
                    "configured" &&
                    environment.Status.StateId ==
                    "configured",
                    "scene configuration must apply and capture environment state",
                    failures);

                Expect(
                    outputAdapter.ApplyCount ==
                        beforeSceneConfigApplyCount + 1 &&
                    outputAdapter.LastSettings.Transparent &&
                    !outputAdapter.LastSettings.Topmost &&
                    !outputAdapter.LastSettings.ClickThrough &&
                    !captured.Overlay.Topmost,
                    "scene configuration must apply overlay settings through the adapter",
                    failures);

                Expect(
                    scene.SetEnvironmentState(
                        "reactive",
                        out var environmentError) &&
                    string.IsNullOrEmpty(
                        environmentError) &&
                    scene.CaptureConfiguration()
                        .EnvironmentStateId ==
                    "reactive",
                    "direct environment state changes must flow through the scene runtime and snapshot",
                    failures);

                var outputSettings =
                    new OverlayOutputSettings(
                        transparent: true,
                        topmost: false,
                        clickThrough: true);

                var beforeOverlayChangeApplyCount = outputAdapter.ApplyCount;
                scene.ApplyOverlayOutput(
                    outputSettings);

                var overlayCapture =
                    scene.CaptureConfiguration().Overlay;

                Expect(
                    outputAdapter.ApplyCount ==
                        beforeOverlayChangeApplyCount + 1 &&
                    outputAdapter.LastSettings.Transparent &&
                    !outputAdapter.LastSettings.Topmost &&
                    outputAdapter.LastSettings.ClickThrough &&
                    overlayCapture.Transparent &&
                    !overlayCapture.Topmost &&
                    overlayCapture.ClickThrough,
                    "individual overlay changes must update both adapter and configuration snapshot",
                    failures);

                var beforeFailedOverlayApplyCount = outputAdapter.ApplyCount;
                outputAdapter.ThrowOnApply =
                    true;
                var overlayApplyFailed = false;

                try
                {
                    scene.ApplyOverlayOutput(
                        new OverlayOutputSettings(
                            transparent: false,
                            topmost: true,
                            clickThrough: false));
                }
                catch (InvalidOperationException)
                {
                    overlayApplyFailed = true;
                }
                finally
                {
                    outputAdapter.ThrowOnApply =
                        false;
                }

                var overlayAfterFailedApply =
                    scene.CaptureConfiguration().Overlay;

                Expect(
                    overlayApplyFailed &&
                    outputAdapter.ApplyCount ==
                        beforeFailedOverlayApplyCount &&
                    overlayAfterFailedApply.Transparent &&
                    !overlayAfterFailedApply.Topmost &&
                    overlayAfterFailedApply.ClickThrough,
                    "failed overlay adapter apply must not commit an unapplied configuration snapshot",
                    failures);

                outputAdapter.ThrowOnSettingsRead =
                    true;

                var overlayPresent =
                    false;
                var overlayResolutionThrew =
                    false;

                try
                {
                    overlayPresent =
                        scene.HasOverlayOutput;
                }
                catch
                {
                    overlayResolutionThrew =
                        true;
                }

                var settingsFailureReadiness =
                    scene.OverlayCaptureReadiness;
                var settingsFailureRecovery =
                    scene.TryRecoverOverlayOutput(
                        out var settingsFailureRecoveryError);

                outputAdapter.ThrowOnSettingsRead =
                    false;
                outputAdapter.ThrowOnStatusRead =
                    true;

                var statusFailureReadiness =
                    scene.OverlayCaptureReadiness;

                outputAdapter.ThrowOnStatusRead =
                    false;

                Expect(
                    !overlayResolutionThrew &&
                    overlayPresent &&
                    ReferenceEquals(
                        GetPrivateField<
                            IOverlayOutputAdapter>(
                                scene,
                                "_overlayOutput"),
                        outputAdapter) &&
                    !settingsFailureReadiness.Ready &&
                    settingsFailureReadiness.Failure ==
                        OverlayCaptureReadinessFailure.Faulted &&
                    !settingsFailureRecovery &&
                    !string.IsNullOrWhiteSpace(
                        settingsFailureRecoveryError) &&
                    !statusFailureReadiness.Ready &&
                    statusFailureReadiness.Failure ==
                        OverlayCaptureReadinessFailure.Faulted,
                    "overlay adapter Settings/Status getter exceptions must be isolated from adapter resolution and converted into readiness/recovery failures",
                    failures);

                var beforeTransactionalFailure =
                    scene.CaptureConfiguration();
                var failingConfiguration =
                    scene.CaptureConfiguration();
                failingConfiguration.Rendering.Width =
                    1024;
                failingConfiguration.Rendering.Height =
                    768;
                failingConfiguration.Rendering.TargetFrameRate =
                    90;
                failingConfiguration.Camera.FieldOfView =
                    61f;
                failingConfiguration.Light.Intensity =
                    1.25f;
                failingConfiguration.EnvironmentStateId =
                    "configured";
                failingConfiguration.Overlay =
                    new OverlayOutputConfiguration
                    {
                        Transparent = false,
                        Topmost = true,
                        ClickThrough = false
                    };

                outputAdapter.ThrowOnApply =
                    true;
                var transactionalApplyFailed =
                    false;

                try
                {
                    scene.ApplyConfiguration(
                        failingConfiguration);
                }
                catch (InvalidOperationException)
                {
                    transactionalApplyFailed =
                        true;
                }
                finally
                {
                    outputAdapter.ThrowOnApply =
                        false;
                }

                var afterTransactionalFailure =
                    scene.CaptureConfiguration();

                Expect(
                    transactionalApplyFailed &&
                    scene.State ==
                        SceneRuntimeState.Faulted &&
                    !string.IsNullOrWhiteSpace(
                        scene.Status.LastError) &&
                    scene.Status.LastError.Contains(
                        "rollback incomplete",
                        StringComparison.Ordinal) &&
                    afterTransactionalFailure.Rendering.Width ==
                        beforeTransactionalFailure.Rendering.Width &&
                    afterTransactionalFailure.Rendering.Height ==
                        beforeTransactionalFailure.Rendering.Height &&
                    afterTransactionalFailure.Rendering.TargetFrameRate ==
                        beforeTransactionalFailure.Rendering.TargetFrameRate &&
                    Math.Abs(
                        afterTransactionalFailure.Camera.FieldOfView -
                        beforeTransactionalFailure.Camera.FieldOfView) <
                        0.0001f &&
                    Math.Abs(
                        afterTransactionalFailure.Light.Intensity -
                        beforeTransactionalFailure.Light.Intensity) <
                        0.0001f &&
                    afterTransactionalFailure.EnvironmentStateId ==
                        beforeTransactionalFailure.EnvironmentStateId &&
                    afterTransactionalFailure.Overlay.Transparent ==
                        beforeTransactionalFailure.Overlay.Transparent &&
                    afterTransactionalFailure.Overlay.Topmost ==
                        beforeTransactionalFailure.Overlay.Topmost &&
                    afterTransactionalFailure.Overlay.ClickThrough ==
                        beforeTransactionalFailure.Overlay.ClickThrough,
                    "incomplete scene configuration rollback must preserve recovered values where possible while marking the scene Faulted",
                    failures);

                Expect(
                    !scene.Initialize() &&
                    scene.State ==
                        SceneRuntimeState.Faulted &&
                    !string.IsNullOrWhiteSpace(
                        scene.Status.LastError),
                    "scene initialization alone must not clear an incomplete configuration rollback fault",
                    failures);

                scene.ApplyConfiguration(
                    beforeTransactionalFailure);

                Expect(
                    scene.State ==
                        SceneRuntimeState.Ready &&
                    string.IsNullOrWhiteSpace(
                        scene.Status.LastError),
                    "a successful full scene configuration apply must clear the rollback-recovery fault before later validation continues",
                    failures);

                configurationTestDirectory =
                    Path.Combine(
                        Path.GetTempPath(),
                        "vcr-p1-validation-" +
                        Guid.NewGuid().ToString("N"));

                var configurationPath =
                    Path.Combine(
                        configurationTestDirectory,
                        "runtime-config.json");

                var configurationStore =
                    new RuntimeConfigurationStore(
                        configurationPath);

                Expect(
                    configurationStore.TrySave(
                        scene.CaptureConfiguration(),
                        out var configurationSaveError) &&
                    string.IsNullOrEmpty(
                        configurationSaveError) &&
                    File.Exists(
                        configurationPath),
                    "configuration store must persist the scene snapshot",
                    failures);

                Expect(
                    configurationStore.TryLoad(
                        out var loadedConfiguration,
                        out var configurationLoadError) &&
                    string.IsNullOrEmpty(
                        configurationLoadError) &&
                    loadedConfiguration.Rendering.Width ==
                        captured.Rendering.Width &&
                    loadedConfiguration.Rendering.Height ==
                        captured.Rendering.Height &&
                    loadedConfiguration.EnvironmentStateId ==
                        "reactive" &&
                    loadedConfiguration.Overlay.ClickThrough,
                    "configuration store must round-trip the current version",
                    failures);

                // The second atomic save retains exactly one prior
                // config generation. Corruption must recover that generation
                // without overwriting the unreadable primary on disk.
                Expect(
                    configurationStore.TrySave(
                        scene.CaptureConfiguration(),
                        out var backupSeedError) &&
                    string.IsNullOrEmpty(backupSeedError) &&
                    File.Exists(configurationPath + ".bak"),
                    "configuration store must retain a previous generation",
                    failures);

                File.WriteAllText(
                    configurationPath,
                    "{ invalid JSON");
                Expect(
                    configurationStore.TryLoad(
                        out var recoveredConfiguration,
                        out var recoveredError) &&
                    string.IsNullOrWhiteSpace(recoveredError) &&
                    !string.IsNullOrWhiteSpace(
                        configurationStore.LastLoadWarning) &&
                    recoveredConfiguration.Rendering.Width ==
                        captured.Rendering.Width &&
                    File.ReadAllText(configurationPath) ==
                        "{ invalid JSON",
                    "corrupt current configuration must recover the last good backup without silently overwriting the source",
                    failures);

                Expect(
                    configurationStore.TrySave(
                        recoveredConfiguration,
                        out var postRecoverySaveError) &&
                    string.IsNullOrEmpty(postRecoverySaveError),
                    "explicit save of a recovered config must succeed",
                    failures);

                File.WriteAllText(configurationPath, "{ second corruption");
                Expect(
                    configurationStore.TryLoad(
                        out var secondRecovery,
                        out var secondRecoveryError) &&
                    string.IsNullOrWhiteSpace(secondRecoveryError) &&
                    !string.IsNullOrWhiteSpace(
                        configurationStore.LastLoadWarning) &&
                    secondRecovery.Rendering.Width ==
                        captured.Rendering.Width,
                    "backup must remain recoverable after saving a previously damaged config",
                    failures);

                // Losing the primary must not discard a valid backup.
                File.Delete(configurationPath);
                Expect(
                    configurationStore.TryLoad(
                        out var recoveredMissingPrimary,
                        out var missingPrimaryError) &&
                    string.IsNullOrEmpty(missingPrimaryError) &&
                    !string.IsNullOrWhiteSpace(
                        configurationStore.LastLoadWarning) &&
                    recoveredMissingPrimary.Rendering.Width ==
                        captured.Rendering.Width &&
                    !File.Exists(configurationPath),
                    "missing primary configuration must recover a valid backup without silently recreating the file",
                    failures);

                var futureEnvelope =
                    new RuntimeConfigurationEnvelope
                    {
                        Version =
                            RuntimeConfigurationStore.CurrentVersion +
                            1,
                        Scene =
                            SceneRuntimeConfiguration.Default
                    };

                File.WriteAllText(
                    configurationPath,
                    JsonUtility.ToJson(
                        futureEnvelope,
                        prettyPrint: true));

                Expect(
                    !configurationStore.TryLoad(
                        out _,
                        out var futureVersionError) &&
                    !string.IsNullOrWhiteSpace(
                        futureVersionError) &&
                    string.IsNullOrWhiteSpace(
                        configurationStore.LastLoadWarning),
                    "configuration store must reject unsupported future versions without recovering a stale backup",
                    failures);

                var beforeSuspendShutdownCount = outputAdapter.ShutdownCount;
                Expect(
                    scene.Suspend() &&
                    scene.State ==
                    SceneRuntimeState.Suspended &&
                    outputAdapter.ShutdownCount ==
                        beforeSuspendShutdownCount + 1 &&
                    capabilityDisposeCount == 0 &&
                    capabilities != null &&
                    capabilities.EnabledCount == 3,
                    "suspend must stop overlay output without disposing active capabilities",
                    failures);

                var suspendedRecoveryReturned =
                    scene.TryRecoverOverlayOutput(
                        out var suspendedRecoveryError);

                Expect(
                    !suspendedRecoveryReturned &&
                    !string.IsNullOrWhiteSpace(
                        suspendedRecoveryError) &&
                    scene.State ==
                        SceneRuntimeState.Suspended,
                    "TryRecoverOverlayOutput must report suspended-state rejection through false/error instead of throwing or mutating lifecycle state",
                    failures);

                var suspendedEnvironmentReturned =
                    scene.SetEnvironmentState(
                        "reactive",
                        out var suspendedEnvironmentError);

                Expect(
                    !suspendedEnvironmentReturned &&
                    !string.IsNullOrWhiteSpace(
                        suspendedEnvironmentError) &&
                    suspendedEnvironmentError.Contains(
                        "Environment state change failed",
                        StringComparison.Ordinal) &&
                    scene.State ==
                        SceneRuntimeState.Suspended,
                    "SetEnvironmentState must report lifecycle rejection through false/error instead of throwing or mutating the suspended scene",
                    failures);

                var suspendedBroadcastReturned =
                    scene.TryApplyBroadcastCaptureTarget(
                        BroadcastCaptureTarget
                            .Minimum720p60,
                        out var suspendedBroadcastError);

                Expect(
                    !suspendedBroadcastReturned &&
                    !string.IsNullOrWhiteSpace(
                        suspendedBroadcastError) &&
                    suspendedBroadcastError.Contains(
                        "Broadcast capture target apply failed",
                        StringComparison.Ordinal) &&
                    scene.State ==
                        SceneRuntimeState.Suspended,
                    "TryApplyBroadcastCaptureTarget must report lifecycle rejection through false/error instead of throwing or mutating the suspended scene",
                    failures);

                var beforeResumeApplyCount = outputAdapter.ApplyCount;
                Expect(
                    scene.Resume() &&
                    scene.State ==
                    SceneRuntimeState.Ready &&
                    outputAdapter.ApplyCount ==
                        beforeResumeApplyCount + 1 &&
                    capabilityDisposeCount == 0,
                    "resume must restore scene presentation without recreating capabilities",
                    failures);

                scene.UnloadCharacter();

                Expect(
                    scene.State ==
                    SceneRuntimeState.Ready,
                    "unloading an empty scene must remain Ready",
                    failures);

                ExpectNoUpdate<
                    SingleCharacterSceneRuntime>(
                    "scene runtime",
                    failures);
                ExpectNoUpdate<
                    DesktopRenderBootstrap>(
                    "render bootstrap",
                    failures);
                ExpectNoUpdate<
                    PrimaryCameraController>(
                    "camera controller",
                    failures);
                ExpectNoUpdate<
                    PrimaryLightController>(
                    "light controller",
                    failures);
                ExpectNoUpdate<
                    BasicEnvironmentRuntime>(
                    "basic environment runtime",
                    failures);

                var beforeShutdownOutputCount = outputAdapter.ShutdownCount;
                void ShutdownOnLoad(SceneRuntimeStatus status)
                {
                    if (scene.State == SceneRuntimeState.LoadingCharacter) scene.Shutdown();
                }
                scene.StatusChanged += ShutdownOnLoad;
                try
                {
                    var interrupted = scene.LoadCharacterAsync(
                        Path.Combine(configurationTestDirectory, "missing-during-shutdown.vrm"));
                    Expect(interrupted.IsCanceled && scene.State == SceneRuntimeState.Stopped,
                        "shutdown during load must not allow a stale import error to overwrite Stopped", failures);
                }
                finally { scene.StatusChanged -= ShutdownOnLoad; }

                Expect(
                    scene.State ==
                    SceneRuntimeState.Stopped,
                    "scene shutdown must end in Stopped state",
                    failures);

                Expect(
                    outputAdapter.ShutdownCount ==
                        beforeShutdownOutputCount + 1,
                    "scene shutdown must shut down the overlay output adapter after the earlier suspend cycle",
                    failures);

                Expect(
                    capabilityDisposeCount == 1 &&
                    capabilityThrowingDisposeCount == 1 &&
                    capabilityAfterThrowDisposeCount == 1 &&
                    scene.Capabilities != null &&
                    ReferenceEquals(
                        scene.Capabilities,
                        capabilities) &&
                    capabilities != null &&
                    capabilities.RegisteredCount == 3 &&
                    capabilities.IsInstantiated(
                        "p1.validation.throwing-dispose") &&
                    scene.Status.LastError != null &&
                    scene.Status.LastError.Contains(
                        "capability disposal",
                        StringComparison.Ordinal),
                    "first scene shutdown must isolate capability disposal failure, finish other cleanup, and retain the retryable registry instance",
                    failures);

                scene.Shutdown();

                Expect(
                    scene.State ==
                        SceneRuntimeState.Stopped &&
                    capabilityDisposeCount == 1 &&
                    capabilityThrowingDisposeCount == 2 &&
                    capabilityAfterThrowDisposeCount == 1 &&
                    scene.Capabilities == null &&
                    capabilities != null &&
                    capabilities.RegisteredCount == 0 &&
                    string.IsNullOrEmpty(
                        scene.Status.LastError),
                    "second scene shutdown must retry retained capability cleanup and release the registry only after disposal succeeds",
                    failures);

                Expect(
                    Application.runInBackground ==
                    originalRunInBackground,
                    "shutdown must restore Application.runInBackground",
                    failures);

                Expect(
                    QualitySettings.vSyncCount ==
                    originalVSync,
                    "shutdown must restore vSyncCount",
                    failures);

                Expect(
                    Application.targetFrameRate ==
                    originalTargetFrameRate,
                    "shutdown must restore targetFrameRate",
                    failures);

                Expect(
                    Approximately(
                        camera.transform.localPosition,
                        originalCameraPosition),
                    "shutdown must restore camera local position",
                    failures);

                Expect(
                    Approximately(
                        camera.transform.localRotation,
                        originalCameraRotation),
                    "shutdown must restore camera local rotation",
                    failures);

                Expect(
                    Math.Abs(
                        camera.fieldOfView -
                        originalCameraFov) <
                    0.0001f &&
                    Math.Abs(
                        camera.nearClipPlane -
                        originalCameraNear) <
                    0.0001f &&
                    Math.Abs(
                        camera.farClipPlane -
                        originalCameraFar) <
                    0.0001f,
                    "shutdown must restore camera projection",
                    failures);

                Expect(
                    camera.clearFlags ==
                    originalCameraClearFlags &&
                    Approximately(
                        camera.backgroundColor,
                        originalCameraBackground) &&
                    camera.allowHDR ==
                    originalCameraHdr &&
                    camera.allowMSAA ==
                    originalCameraMsaa,
                    "shutdown must restore camera render-surface settings",
                    failures);

                Expect(
                    light.enabled ==
                    originalLightEnabled &&
                    Approximately(
                        light.transform.localRotation,
                        originalLightRotation) &&
                    Approximately(
                        light.color,
                        originalLightColor) &&
                    Math.Abs(
                        light.intensity -
                        originalLightIntensity) <
                    0.0001f &&
                    light.shadows ==
                    originalLightShadows,
                    "shutdown must restore primary light settings",
                    failures);


                applicationRoot =
                    new GameObject(
                        "VCR P1 Application Bootstrap Validation");

                var applicationCharacter =
                    new GameObject("Character");
                applicationCharacter.transform.SetParent(
                    applicationRoot.transform,
                    false);
                applicationCharacter.AddComponent<
                    Vrm10CharacterLoader>();

                applicationRoot.AddComponent<
                    DesktopRenderBootstrap>();

                var applicationOverlay =
                    applicationRoot.AddComponent<
                        P1TestOverlayOutputAdapter>();

                var applicationScene =
                    applicationRoot.AddComponent<
                        SingleCharacterSceneRuntime>();

                var applicationBootstrap =
                    applicationRoot.AddComponent<
                        ApplicationRuntimeBootstrap>();

                var applicationConfiguration =
                    SceneRuntimeConfiguration.Default;
                applicationConfiguration.Rendering.ResolutionPreset =
                    RenderResolutionPreset.Custom;
                applicationConfiguration.Rendering.Width = 960;
                applicationConfiguration.Rendering.Height = 540;

                var applicationConfigurationPath =
                    Path.Combine(
                        configurationTestDirectory,
                        "application-config.json");

                var applicationStore =
                    new RuntimeConfigurationStore(
                        applicationConfigurationPath);

                Expect(
                    applicationStore.TrySave(
                        applicationConfiguration,
                        out var applicationSeedError) &&
                    string.IsNullOrEmpty(
                        applicationSeedError),
                    "application bootstrap validation config must be seeded",
                    failures);

                var applicationBaseline =
                    applicationScene.CaptureConfiguration();

                var failedApplicationOptions =
                    ApplicationLaunchOptions.Parse(
                        new[]
                        {
                            "--vcr-config=" +
                            applicationConfigurationPath,
                            "--vcr-vrm=" +
                            Path.Combine(
                                configurationTestDirectory,
                                "missing-startup-avatar.vrm")
                        });

                Exception applicationStartupFailure =
                    null;

                try
                {
                    applicationBootstrap
                        .StartRuntimeAsync(
                            failedApplicationOptions)
                        .GetAwaiter()
                        .GetResult();
                }
                catch (Exception exception)
                {
                    applicationStartupFailure =
                        exception;
                }

                var applicationAfterFailedStartup =
                    applicationScene.CaptureConfiguration();

                Expect(
                    applicationStartupFailure is
                        FileNotFoundException &&
                    !applicationBootstrap.IsStarted &&
                    applicationBootstrap.ConfigurationPath ==
                        null &&
                    applicationScene.State ==
                        SceneRuntimeState.Ready &&
                    applicationAfterFailedStartup
                        .Rendering.Width ==
                        applicationBaseline.Rendering.Width &&
                    applicationAfterFailedStartup
                        .Rendering.Height ==
                        applicationBaseline.Rendering.Height,
                    "failed application startup must restore the pre-attempt scene configuration and remain retryable",
                    failures);

                var applicationOptions =
                    ApplicationLaunchOptions.Parse(
                        new[]
                        {
                            "--vcr-config=" +
                            applicationConfigurationPath
                        });

                var applicationStarted =
                    applicationBootstrap
                        .StartRuntimeAsync(
                            applicationOptions)
                        .GetAwaiter()
                        .GetResult();

                Expect(
                    applicationStarted &&
                    applicationBootstrap.IsStarted &&
                    applicationBootstrap.ConfigurationPath ==
                        Path.GetFullPath(
                            applicationConfigurationPath) &&
                    applicationScene.CaptureConfiguration()
                        .Rendering.Width ==
                        960 &&
                    applicationScene.CaptureConfiguration()
                        .Rendering.Height ==
                        540,
                    "application bootstrap must load persisted configuration before normal runtime use",
                    failures);

                var applicationCapabilityDisposeCount =
                    0;
                var applicationCapabilities =
                    applicationScene.Capabilities;

                Expect(
                    applicationCapabilities != null &&
                    applicationCapabilities.Register(
                        "p1.application.dispose-retry",
                        () =>
                            new ProbeDisposable(
                                () =>
                                {
                                    applicationCapabilityDisposeCount++;

                                    if (applicationCapabilityDisposeCount == 1)
                                    {
                                        throw new InvalidOperationException(
                                            "expected application capability dispose failure");
                                    }
                                })) &&
                    applicationCapabilities.Enable(
                        "p1.application.dispose-retry",
                        out var applicationCapabilityError) &&
                    string.IsNullOrEmpty(
                        applicationCapabilityError),
                    "application shutdown retry validation capability must enable successfully",
                    failures);

                var applicationSuspended =
                    applicationBootstrap.Suspend();

                Expect(
                    applicationSuspended &&
                    applicationScene.State ==
                        SceneRuntimeState.Suspended,
                    "application bootstrap suspend must propagate scene suspend success and state",
                    failures);

                var applicationResumed =
                    applicationBootstrap.Resume();

                Expect(
                    applicationResumed &&
                    applicationScene.State ==
                        SceneRuntimeState.Ready,
                    "application bootstrap resume must propagate scene resume success and state",
                    failures);

                Expect(
                    applicationBootstrap.SaveConfiguration(
                        out var applicationSaveError) &&
                    string.IsNullOrEmpty(
                        applicationSaveError),
                    "application bootstrap must save the current scene configuration",
                    failures);

                // A failed reload must inhibit implicit exit persistence:
                // the user may still need to recover both original files.
                File.WriteAllText(applicationConfigurationPath, "{ bad config");
                File.WriteAllBytes(
                    applicationConfigurationPath + ".bak",
                    new byte[] { 0xff, 0xfe });
                var failedReload = applicationBootstrap.ReloadSavedConfiguration(
                    out var failedReloadError);
                Expect(
                    !failedReload &&
                    !string.IsNullOrWhiteSpace(failedReloadError) &&
                    applicationBootstrap.AutomaticConfigurationSaveSuppressed &&
                    !string.IsNullOrWhiteSpace(
                        applicationBootstrap.LastConfigurationLoadError) &&
                    File.ReadAllText(applicationConfigurationPath) ==
                        "{ bad config" &&
                    applicationScene.State == SceneRuntimeState.Ready,
                    "unrecoverable settings reload must preserve disk data and inhibit automatic save without stopping the scene",
                    failures);

                // An explicit operator save is allowed to commit the current
                // running configuration and clears only the automatic guard.
                var explicitRecoverySaved =
                    applicationBootstrap.SaveConfiguration(
                        out var explicitRecoverySaveError);
                var backupAfterFailedLoad =
                    new RuntimeConfigurationStore(
                        applicationConfigurationPath + ".bak");
                Expect(
                    explicitRecoverySaved &&
                    string.IsNullOrEmpty(explicitRecoverySaveError) &&
                    !applicationBootstrap.AutomaticConfigurationSaveSuppressed &&
                    string.IsNullOrEmpty(
                        applicationBootstrap.LastConfigurationLoadError) &&
                    backupAfterFailedLoad.TryLoad(
                        out var repairedFallback,
                        out var repairedFallbackError) &&
                    string.IsNullOrEmpty(repairedFallbackError) &&
                    repairedFallback.Rendering.Width ==
                        applicationScene.CaptureConfiguration().Rendering.Width,
                    "explicit settings save must restore a valid backup even when both previous generations were unreadable",
                    failures);

                // A usable backup also requires an explicit confirmation
                // before a normal quit rotates away the unreadable primary.
                Expect(
                    applicationBootstrap.SaveConfiguration(
                        out var healthyBackupSaveError) &&
                    string.IsNullOrEmpty(healthyBackupSaveError) &&
                    File.Exists(applicationConfigurationPath + ".bak"),
                    "setup for backup-recovery automatic-save guard",
                    failures);
                File.WriteAllText(
                    applicationConfigurationPath,
                    "{ damaged primary after backup");
                var recoveredReload =
                    applicationBootstrap.ReloadSavedConfiguration(
                        out var recoveredReloadError);
                Expect(
                    recoveredReload &&
                    string.IsNullOrWhiteSpace(recoveredReloadError) &&
                    applicationBootstrap.AutomaticConfigurationSaveSuppressed &&
                    !string.IsNullOrWhiteSpace(
                        applicationBootstrap.LastConfigurationLoadWarning) &&
                    string.IsNullOrWhiteSpace(
                        applicationBootstrap.LastConfigurationLoadError) &&
                    File.ReadAllText(applicationConfigurationPath) ==
                        "{ damaged primary after backup",
                    "successful backup recovery must not enable exit autosave before user confirmation",
                    failures);
                Expect(
                    applicationBootstrap.SaveConfiguration(
                        out var confirmedRecoverySaveError) &&
                    string.IsNullOrWhiteSpace(confirmedRecoverySaveError) &&
                    !applicationBootstrap.AutomaticConfigurationSaveSuppressed &&
                    string.IsNullOrWhiteSpace(
                        applicationBootstrap.LastConfigurationLoadWarning),
                    "explicitly saving recovered settings must clear pending recovery warning and autosave guard",
                    failures);

                applicationOverlay.ThrowOnSettingsRead =
                    true;

                var captureFailureSaveResult =
                    applicationBootstrap.SaveConfiguration(
                        out var captureFailureSaveError);

                applicationOverlay.ThrowOnSettingsRead =
                    false;

                Expect(
                    !captureFailureSaveResult &&
                    !string.IsNullOrWhiteSpace(
                        captureFailureSaveError) &&
                    captureFailureSaveError.Contains(
                        "Runtime configuration capture/save failed",
                        StringComparison.Ordinal) &&
                    applicationBootstrap.IsStarted &&
                    applicationScene.State ==
                        SceneRuntimeState.Ready,
                    "application configuration capture exceptions must be returned through false/error without aborting the running scene",
                    failures);

                File.Delete(
                    applicationConfigurationPath);
                Directory.CreateDirectory(
                    applicationConfigurationPath);

                var applicationShutdownResult =
                    applicationBootstrap.Shutdown(
                        saveConfiguration: true,
                        out var applicationShutdownError);

                Expect(
                    !applicationShutdownResult &&
                    !string.IsNullOrWhiteSpace(
                        applicationShutdownError) &&
                    applicationShutdownError.Contains(
                        "capability disposal",
                        StringComparison.Ordinal) &&
                    !applicationBootstrap.IsStarted &&
                    applicationScene.State ==
                        SceneRuntimeState.Stopped &&
                    applicationCapabilityDisposeCount == 1 &&
                    applicationScene.Capabilities != null &&
                    ReferenceEquals(
                        applicationScene.Capabilities,
                        applicationCapabilities),
                    "application bootstrap must report scene cleanup failure while still stopping the scene and retaining retryable capability ownership",
                    failures);

                var applicationShutdownRetry =
                    applicationBootstrap.Shutdown(
                        saveConfiguration: false,
                        out var applicationShutdownRetryError);

                Expect(
                    applicationShutdownRetry &&
                    string.IsNullOrWhiteSpace(
                        applicationShutdownRetryError) &&
                    applicationCapabilityDisposeCount == 2 &&
                    applicationScene.Capabilities == null &&
                    applicationScene.State ==
                        SceneRuntimeState.Stopped,
                    "repeated application shutdown must retry retained scene cleanup and succeed once capability disposal completes",
                    failures);

                Expect(
                    !applicationBootstrap
                        .StartRuntimeAsync(
                            applicationOptions)
                        .GetAwaiter()
                        .GetResult() &&
                    !applicationBootstrap.IsStarted &&
                    applicationScene.State ==
                        SceneRuntimeState.Stopped,
                    "application bootstrap must reject restart while shutdown is latched instead of racing startup against a stopped scene",
                    failures);
            }
            catch (Exception exception)
            {
                failures.Add(
                    "unexpected exception: " +
                    exception);
            }
            finally
            {
                Application.runInBackground =
                    originalRunInBackground;
                QualitySettings.vSyncCount =
                    originalVSync;
                Application.targetFrameRate =
                    originalTargetFrameRate;

                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(
                        root);
                }

                if (applicationRoot != null)
                {
                    UnityEngine.Object.DestroyImmediate(
                        applicationRoot);
                }

                if (!string.IsNullOrWhiteSpace(
                        configurationTestDirectory) &&
                    Directory.Exists(
                        configurationTestDirectory))
                {
                    Directory.Delete(
                        configurationTestDirectory,
                        recursive: true);
                }
            }

            ValidateLifecycleFailureContainment(
                failures);
            ValidateDestroyedInterfaceAdapters(
                failures);
            ValidateDestroyedTrackingProviders(
                failures);

            if (failures.Count == 0)
            {
                Debug.Log(
                    "VCR P1 renderer core validation: PASS " +
                    "(graphics clamps, scene lifecycle, camera/light adapters, overlay lifecycle, environment hook, capability lifecycle, application bootstrap, suspend/resume, configuration persistence/versioning, runtime restore, no per-frame coordinator loops)");
                return true;
            }

            Debug.LogError(
                "VCR P1 renderer core validation: FAIL\n" +
                string.Join("\n", failures));
            return false;
        }

        private static void ValidateTrackingFreshness(List<string> failures)
        {
            // No native graph is started. Deliver a late callback to both disposed sources.
            foreach (var source in new ITrackingSource[] {
                new VCR.Runtime.Tracking.MediaPipe.MediaPipeFaceSource(new byte[] { 1 }),
                new VCR.Runtime.Tracking.MediaPipe.MediaPipeHolisticSource(new byte[] { 1 }) })
            {
                source.Stop();
                source.Dispose();
                source.Dispose();
                var type = source.GetType();
                var callback = type.GetMethod("OnResult", BindingFlags.Instance | BindingFlags.NonPublic);
                callback.Invoke(source, new object[] { null, null, 123L });
                Expect(source.Health.State == TrackingSourceHealthState.Stopped &&
                    !source.TryTakeLatest(out _) && (long)type.GetProperty("ResultCount").GetValue(source) == 0,
                    "late callback after disposal must not publish a frame for " + source.SourceId, failures);
            }
            var resolver = new TrackingPresenceResolver(0, 0, 100);
            var frame = new TrackingFrame(1, 1000, TrackingRegion.Face, 1f, true);
            resolver.Reset(1000);
            resolver.Update(1000, frame, true, null, false);
            var boundary = resolver.Update(1100, frame, true, null, false);
            var stalled = resolver.Update(1101, frame, true, null, false);
            var repeated = resolver.Update(1200, frame, true, null, false);
            var resumed = resolver.Update(1300,
                new TrackingFrame(2, 1300, TrackingRegion.Face, 1f, true), true, null, false);
            Expect(boundary.AnySourceAvailable && !stalled.AnySourceAvailable &&
                stalled.HasEvent(TrackingPresenceEvents.TrackingSourceLost) &&
                !repeated.HasEvent(TrackingPresenceEvents.TrackingSourceLost) &&
                resumed.AnySourceAvailable && resumed.HasEvent(TrackingPresenceEvents.TrackingSourceRestored),
                "stale frame must signal one loss and fresh input must restore tracking", failures);
            resolver.Reset(1400);
            Expect(!resolver.Snapshot.AnySourceAvailable && !resolver.Snapshot.SubjectEvidence,
                "stopping tracking must clear previous subject evidence", failures);
        }

        private static void ValidateModelInterruptions(SingleCharacterSceneRuntime scene,
            Vrm10CharacterLoader loader, List<string> failures)
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".vrm");
            var previous = ModelSessionController.RememberedPath;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var model = new GameObject("P1 inactive replacement sentinel");
            model.SetActive(false);
            var current = typeof(Vrm10CharacterLoader).GetProperty("Current");
            var currentPath = typeof(Vrm10CharacterLoader).GetProperty("CurrentPath");
            GameObject shellObject = null;
            try
            {
                File.WriteAllBytes(path, Array.Empty<byte>());
                // Empty files fail before import. A disabled component supplies identity only.
                var sentinel = model.AddComponent<UniVRM10.Vrm10Instance>();
                current.SetValue(loader, sentinel);
                currentPath.SetValue(loader, path);
                foreach (var reload in new[] { false, true })
                {
                    shellObject = new GameObject("P1 interrupted model operation");
                    shellObject.SetActive(false);
                    var shell = shellObject.AddComponent<WorkspaceToolkitShell>();
                    var label = new Label("untouched");
                    SetPrivateField(shell, "sceneRuntime", scene);
                    SetPrivateField(shell, "_nativeModelPathOverride", path);
                    SetPrivateField(shell, reload ? "_actionResult" : "_sourcesFeedback", label);
                    void ReplaceShell(SceneRuntimeStatus status)
                    {
                        if (scene.State != SceneRuntimeState.LoadingCharacter) return;
                        UnityEngine.Object.DestroyImmediate(shellObject);
                        shellObject = new GameObject("P1 recreated shell");
                        shellObject.SetActive(false);
                        var replacement = shellObject.AddComponent<WorkspaceToolkitShell>();
                        SetPrivateField(replacement, "sceneRuntime", scene);
                        SetPrivateField(replacement, reload ? "_actionResult" : "_sourcesFeedback", label);
                    }
                    scene.StatusChanged += ReplaceShell;
                    try
                    {
                        typeof(WorkspaceToolkitShell).GetMethod(
                            reload ? "ReloadActiveCharacter" : "LoadModelFromPath", flags).Invoke(shell, null);
                    }
                    finally { scene.StatusChanged -= ReplaceShell; }
                    Expect(shell == null && shellObject != null &&
                        shellObject.GetComponent<WorkspaceToolkitShell>() != null &&
                        label.text == "untouched" && scene.State == SceneRuntimeState.CharacterReady &&
                        scene.CurrentCharacter == sentinel && scene.CurrentCharacterPath == path &&
                        !string.IsNullOrEmpty(scene.Status.LastError) &&
                        ModelSessionController.RememberedPath == previous,
                        "failed load/reload must preserve prior model and leave recreated UI untouched", failures);
                    UnityEngine.Object.DestroyImmediate(shellObject);
                }

                using (var cancel = new System.Threading.CancellationTokenSource())
                {
                    void CancelLoad(SceneRuntimeStatus status)
                    {
                        if (scene.State == SceneRuntimeState.LoadingCharacter) cancel.Cancel();
                    }
                    scene.StatusChanged += CancelLoad;
                    try
                    {
                        var task = scene.ReloadCharacterAsync(cancel.Token);
                        Expect(task.IsCanceled && scene.State == SceneRuntimeState.CharacterReady &&
                            scene.CurrentCharacter == sentinel && string.IsNullOrEmpty(scene.Status.LastError),
                            "cancel during reload must restore previous model state", failures);
                    }
                    finally { scene.StatusChanged -= CancelLoad; }
                }
                current.SetValue(loader, null);
                currentPath.SetValue(loader, null);
                scene.UnloadCharacter();
                void SuspendLoad(SceneRuntimeStatus status)
                {
                    if (scene.State == SceneRuntimeState.LoadingCharacter) scene.Suspend();
                }
                scene.StatusChanged += SuspendLoad;
                try
                {
                    var interrupted = scene.LoadCharacterAsync(path);
                    Expect(interrupted.IsCanceled && scene.State == SceneRuntimeState.Suspended,
                        "suspend during load must preempt file validation and late fault writes", failures);
                }
                finally { scene.StatusChanged -= SuspendLoad; }
                Expect(scene.Resume() && scene.State == SceneRuntimeState.Ready,
                    "interrupted empty scene must resume Ready", failures);
            }
            finally
            {
                current.SetValue(loader, null);
                currentPath.SetValue(loader, null);
                if (shellObject != null) UnityEngine.Object.DestroyImmediate(shellObject);
                UnityEngine.Object.DestroyImmediate(model);
                File.Delete(path);
            }
        }

        private static void ValidateLifecycleFailureContainment(
            List<string> failures)
        {
            GameObject suspendRoot = null;
            GameObject resumeRoot = null;
            GameObject shutdownRetryRoot = null;

            try
            {
                suspendRoot =
                    new GameObject(
                        "P1 Suspend Failure Containment");
                suspendRoot.AddComponent<
                    Vrm10CharacterLoader>();
                suspendRoot.AddComponent<
                    DesktopRenderBootstrap>();
                var suspendOverlay =
                    suspendRoot.AddComponent<
                        P1TestOverlayOutputAdapter>();
                var suspendScene =
                    suspendRoot.AddComponent<
                        SingleCharacterSceneRuntime>();

                Expect(
                    suspendScene.Initialize(),
                    "suspend failure containment scene must initialize",
                    failures);

                suspendOverlay.ThrowOnShutdown =
                    true;

                var suspendResult =
                    suspendScene.Suspend();

                Expect(
                    !suspendResult &&
                    suspendScene.State ==
                        SceneRuntimeState.Faulted &&
                    !string.IsNullOrWhiteSpace(
                        suspendScene.Status.LastError) &&
                    suspendScene.Status.LastError.Contains(
                        "Scene suspend failed",
                        StringComparison.Ordinal),
                    "overlay shutdown exceptions must be contained by Suspend and leave the scene explicitly Faulted",
                    failures);

                resumeRoot =
                    new GameObject(
                        "P1 Resume Failure Containment");
                resumeRoot.AddComponent<
                    Vrm10CharacterLoader>();
                resumeRoot.AddComponent<
                    DesktopRenderBootstrap>();
                var resumeOverlay =
                    resumeRoot.AddComponent<
                        P1TestOverlayOutputAdapter>();
                var resumeScene =
                    resumeRoot.AddComponent<
                        SingleCharacterSceneRuntime>();

                Expect(
                    resumeScene.Initialize() &&
                    resumeScene.Suspend(),
                    "resume failure containment scene must initialize and suspend",
                    failures);

                resumeOverlay.ThrowOnApply =
                    true;

                var resumeResult =
                    resumeScene.Resume();

                Expect(
                    !resumeResult &&
                    resumeScene.State ==
                        SceneRuntimeState.Faulted &&
                    !string.IsNullOrWhiteSpace(
                        resumeScene.Status.LastError) &&
                    resumeScene.Status.LastError.Contains(
                        "Scene resume failed",
                        StringComparison.Ordinal),
                    "overlay apply exceptions must be contained by Resume and leave the scene explicitly Faulted",
                    failures);

                shutdownRetryRoot =
                    new GameObject(
                        "P1 Shutdown Failure Retry");
                shutdownRetryRoot.AddComponent<
                    Vrm10CharacterLoader>();
                shutdownRetryRoot.AddComponent<
                    DesktopRenderBootstrap>();
                var shutdownRetryOverlay =
                    shutdownRetryRoot.AddComponent<
                        P1TestOverlayOutputAdapter>();
                var shutdownRetryScene =
                    shutdownRetryRoot.AddComponent<
                        SingleCharacterSceneRuntime>();

                Expect(
                    shutdownRetryScene.Initialize(),
                    "shutdown retry containment scene must initialize",
                    failures);

                shutdownRetryOverlay.ThrowOnShutdown =
                    true;
                shutdownRetryScene.Shutdown();

                Expect(
                    shutdownRetryScene.State ==
                        SceneRuntimeState.Stopped &&
                    shutdownRetryScene.Capabilities == null &&
                    shutdownRetryOverlay.ShutdownCount == 0 &&
                    !string.IsNullOrWhiteSpace(
                        shutdownRetryScene.Status.LastError) &&
                    shutdownRetryScene.Status.LastError.Contains(
                        "overlay output shutdown",
                        StringComparison.Ordinal),
                    "scene shutdown must retain non-capability cleanup failure state after finishing the remaining cleanup steps",
                    failures);

                shutdownRetryOverlay.ThrowOnShutdown =
                    false;
                shutdownRetryScene.Shutdown();

                Expect(
                    shutdownRetryScene.State ==
                        SceneRuntimeState.Stopped &&
                    shutdownRetryScene.Capabilities == null &&
                    shutdownRetryOverlay.ShutdownCount == 1 &&
                    string.IsNullOrWhiteSpace(
                        shutdownRetryScene.Status.LastError),
                    "repeated scene shutdown must retry non-capability cleanup failures even after the capability registry was released",
                    failures);
            }
            catch (Exception exception)
            {
                failures.Add(
                    "scene lifecycle failure containment unexpected exception: " +
                    exception);
            }
            finally
            {
                if (suspendRoot != null)
                {
                    UnityEngine.Object.DestroyImmediate(
                        suspendRoot);
                }

                if (resumeRoot != null)
                {
                    UnityEngine.Object.DestroyImmediate(
                        resumeRoot);
                }

                if (shutdownRetryRoot != null)
                {
                    UnityEngine.Object.DestroyImmediate(
                        shutdownRetryRoot);
                }
            }
        }

        private static void ValidateDestroyedInterfaceAdapters(
            List<string> failures)
        {
            GameObject root = null;

            try
            {
                root =
                    new GameObject(
                        "P1 Destroyed Interface Adapter Validation");

                var scene =
                    root.AddComponent<
                        SingleCharacterSceneRuntime>();
                var overlay =
                    root.AddComponent<
                        P1TestOverlayOutputAdapter>();
                var environment =
                    root.AddComponent<
                        BasicEnvironmentRuntime>();

                SetPrivateField(
                    scene,
                    "overlayOutputBehaviour",
                    overlay);
                SetPrivateField(
                    scene,
                    "_overlayOutput",
                    overlay);
                SetPrivateField(
                    scene,
                    "environmentRuntimeBehaviour",
                    environment);
                SetPrivateField(
                    scene,
                    "_environmentRuntime",
                    environment);

                UnityEngine.Object.DestroyImmediate(
                    overlay);
                UnityEngine.Object.DestroyImmediate(
                    environment);

                Expect(
                    !scene.HasOverlayOutput &&
                    GetPrivateField<
                        IOverlayOutputAdapter>(
                            scene,
                            "_overlayOutput") ==
                        null,
                    "destroyed overlay adapters cached through an interface must be treated as unavailable",
                    failures);

                var readiness =
                    scene.OverlayCaptureReadiness;

                Expect(
                    !readiness.Ready &&
                    readiness.Failure ==
                        OverlayCaptureReadinessFailure.NotActive,
                    "overlay readiness must discard a destroyed cached adapter instead of reusing its managed interface reference",
                    failures);

                Expect(
                    scene.EnvironmentRuntime == null,
                    "destroyed environment runtimes cached through an interface must be treated as unavailable",
                    failures);

                var replacementOverlay =
                    root.AddComponent<
                        P1TestOverlayOutputAdapter>();
                var replacementEnvironment =
                    root.AddComponent<
                        BasicEnvironmentRuntime>();
                replacementEnvironment.Configure(
                    "environment.p1.replacement",
                    "default",
                    EnvironmentUpdatePolicy.Static,
                    EnvironmentSpaceMode.World);

                Expect(
                    scene.HasOverlayOutput &&
                    ReferenceEquals(
                        GetPrivateField<
                            IOverlayOutputAdapter>(
                                scene,
                                "_overlayOutput"),
                        replacementOverlay),
                    "overlay output availability probe must re-resolve a live replacement after the cached Unity adapter is destroyed",
                    failures);

                Expect(
                    ReferenceEquals(
                        scene.EnvironmentRuntime,
                        replacementEnvironment),
                    "environment runtime getter must re-resolve a live replacement after the cached Unity runtime is destroyed",
                    failures);
            }
            finally
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(
                        root);
                }
            }
        }

        private static void ValidateDestroyedTrackingProviders(
            List<string> failures)
        {
            GameObject root = null;

            try
            {
                root =
                    new GameObject(
                        "P1 Destroyed Tracking Provider Validation");
                root.SetActive(false);

                var faceTarget =
                    root.AddComponent<
                        Vrm10TrackingTarget>();
                var poseTarget =
                    root.AddComponent<
                        Vrm10HumanoidPoseTarget>();
                var loader =
                    root.AddComponent<
                        Vrm10CharacterLoader>();
                var provider =
                    root.AddComponent<
                        P1FakeTrackingProvider>();

                ITrackingFrameProvider staleProvider =
                    provider;

                faceTarget.SetTrackingProvider(
                    staleProvider);
                faceTarget.SubmitFace(
                    new NormalizedFaceState(
                        TrackingQuaternion.Identity,
                        TrackingVector3.Zero,
                        new float[
                            (int)FaceCoefficient.Count]));

                poseTarget.SetTrackingProvider(
                    staleProvider);

                // Current target caches immutable frame identities, not
                // the retired per-domain sequence counters.
                SetPrivateField(
                    faceTarget,
                    "_lastFaceFrame",
                    new TrackingFrame(
                        7L,
                        10L,
                        TrackingRegion.Face,
                        1f,
                        true,
                        face: new NormalizedFaceState(
                            TrackingQuaternion.Identity,
                            TrackingVector3.Zero,
                            new float[(int)FaceCoefficient.Count])));

                UnityEngine.Object.DestroyImmediate(
                    provider);

                InvokePrivateUpdate(
                    faceTarget);
                InvokePrivateUpdate(
                    poseTarget);

                Expect(
                    GetPrivateField<
                        ITrackingFrameProvider>(
                            faceTarget,
                            "_provider") == null &&
                    GetPrivateField<
                        NormalizedFaceState>(
                            faceTarget,
                            "_latestFace") == null &&
                    GetPrivateField<TrackingFrame>(
                        faceTarget,
                        "_lastFaceFrame") == null &&
                    GetPrivateField<TrackingFrame>(
                        faceTarget,
                        "_lastBodyFrame") == null,
                    "VRM face/body target must clear a destroyed tracking provider, stale snapshots, and frame-identity caches before bounded rediscovery",
                    failures);

                Expect(
                    GetPrivateField<
                        ITrackingFrameProvider>(
                            poseTarget,
                            "_provider") == null &&
                    GetPrivateField<bool>(
                        poseTarget,
                        "_poseUnavailable") &&
                    GetPrivateField<bool>(
                        poseTarget,
                        "_expressionsUnavailable"),
                    "VRM humanoid target must mark pose and expressions unavailable when its cached tracking provider is destroyed",
                    failures);

                loader.SetTrackingProvider(
                    staleProvider);

                Expect(
                    GetPrivateField<MonoBehaviour>(
                        loader,
                        "trackingProviderBehaviour") ==
                    null,
                    "VRM character loader must reject a destroyed tracking provider instead of retaining its MonoBehaviour backing reference",
                    failures);
            }
            catch (Exception exception)
            {
                failures.Add(
                    "destroyed VRM tracking provider validation unexpected exception: " +
                    exception);
            }
            finally
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(
                        root);
                }
            }
        }

        private static void InvokePrivateUpdate(
            MonoBehaviour target)
        {
            var method =
                target.GetType().GetMethod(
                    "Update",
                    BindingFlags.Instance |
                    BindingFlags.NonPublic);

            if (method == null)
            {
                throw new MissingMethodException(
                    target.GetType().FullName,
                    "Update");
            }

            method.Invoke(
                target,
                null);
        }

        private static T GetPrivateField<T>(
            object target,
            string fieldName)
        {
            var field =
                target.GetType().GetField(
                    fieldName,
                    BindingFlags.Instance |
                    BindingFlags.NonPublic);

            if (field == null)
            {
                throw new MissingFieldException(
                    target.GetType().FullName,
                    fieldName);
            }

            return (T)field.GetValue(
                target);
        }

        private static void SetPrivateField(
            object target,
            string fieldName,
            object value)
        {
            var field =
                target.GetType().GetField(
                    fieldName,
                    BindingFlags.Instance |
                    BindingFlags.NonPublic);

            if (field == null)
            {
                throw new MissingFieldException(
                    target.GetType().FullName,
                    fieldName);
            }

            field.SetValue(
                target,
                value);
        }

        private static void ExpectNoUpdate<T>(
            string name,
            List<string> failures)
        {
            Expect(
                !DeclaresPerFrameUpdate(
                    typeof(T)),
                name +
                " must not add a per-frame Update loop",
                failures);
        }

        private static bool DeclaresPerFrameUpdate(
            Type type)
        {
            return type.GetMethod(
                       "Update",
                       BindingFlags.Instance |
                       BindingFlags.Public |
                       BindingFlags.NonPublic |
                       BindingFlags.DeclaredOnly) !=
                   null;
        }

        private static bool Approximately(
            Vector3 a,
            Vector3 b)
        {
            return
                (a - b).sqrMagnitude <
                0.000001f;
        }

        private static bool Approximately(
            Quaternion a,
            Quaternion b)
        {
            return
                Math.Abs(
                    Quaternion.Dot(a, b)) >
                0.999999f;
        }

        private static bool Approximately(
            Color a,
            Color b)
        {
            return
                Math.Abs(a.r - b.r) < 0.0001f &&
                Math.Abs(a.g - b.g) < 0.0001f &&
                Math.Abs(a.b - b.b) < 0.0001f &&
                Math.Abs(a.a - b.a) < 0.0001f;
        }

        private sealed class ProbeDisposable :
            IDisposable
        {
            private readonly Action _onDispose;
            private bool _disposed;

            public ProbeDisposable(
                Action onDispose)
            {
                _onDispose = onDispose;
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                // A failed disposal must remain retryable by the registry.
                // Mark success only after the callback completes.
                _onDispose?.Invoke();
                _disposed = true;
            }
        }

        private static void Expect(
            bool condition,
            string message,
            List<string> failures)
        {
            if (!condition)
            {
                failures.Add(message);
            }
        }
    }

    internal sealed class P1FakeTrackingProvider :
        MonoBehaviour,
        ITrackingFrameProvider
    {
        public bool TryGetLatestFace(
            out TrackingFrame frame)
        {
            frame = null;
            return false;
        }

        public bool TryGetLatestBodyHands(
            out TrackingFrame frame)
        {
            frame = null;
            return false;
        }

        public bool TryGetLatestHumanoidPose(
            out TrackingFrame frame)
        {
            frame = null;
            return false;
        }

        public bool TryGetLatestExpressions(
            out TrackingFrame frame)
        {
            frame = null;
            return false;
        }
    }
}
