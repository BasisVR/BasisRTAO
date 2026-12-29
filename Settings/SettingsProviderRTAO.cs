using System;
using System.Collections.Generic;
using Basis.Scripts.Drivers;
using Basis.Scripts.Rendering;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]

#if !UNITY_ANDROID && !UNITY_WEBGL
namespace Basis.BasisUI
{
    public static class SettingsProviderRTAO
    {
        [RuntimeInitializeOnLoadMethod]
        private static void Register()
        {
            SettingsProvider.AddPackageSection(SettingsPackageSlot.GraphicsLighting, 10, BuildSection, ResetDefaults);
            SettingsProvider.AddPackageSection(SettingsPackageSlot.GraphicsDeveloper, 0, BuildDeveloperRows);
        }

        private static void ResetDefaults()
        {
            BasisSettingsDefaults.UseRayTracedAmbientOcclusion.ResetToDefault();
            BasisSettingsDefaults.AmbientOcclusionSolution.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionMode.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionQuality.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionIntensity.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionRadius.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionLayers.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionNormalBias.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionDistanceBias.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionFalloff.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionPower.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionFadeStart.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionFadeEnd.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionSpecularRelief.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionSkinnedMeshes.ResetToDefault();
            BasisSettingsDefaults.GizmoAvatarProxy.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionDirectStrength.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionDenoise.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionOtherCameras.ResetToDefault();
            BasisSettingsDefaults.RayTracedAmbientOcclusionApply.ResetToDefault();
        }

        /// <summary>The line under a row's name. A framework from before it had one shows the tooltip alone.</summary>
        private static void Describe(PanelComponent row, string key)
        {
            if (BasisLocalization.TryGet(key, out string line))
            {
                row.Descriptor.SetDescription(line);
            }
        }

        /// <summary>The card for the rows of a section that also holds a fold, so that the fold stands below the card and not in it.</summary>
        private static PanelElementDescriptor AddCard(PanelElementDescriptor box)
        {
            box.SetBackgroundVisible(false);
            PanelElementDescriptor card = PanelElementDescriptor.CreateNew(PanelElementDescriptor.ElementStyles.Group, box.ContentParent);
            if (card.Header != null)
            {
                card.Header.gameObject.SetActive(false);
            }
            return card;
        }

        private static void BuildSection(RectTransform container, RectTransform page)
        {
            PanelSectionToggle rtaoToggle = PanelSectionToggle.CreateNewEntry(container);
            PanelElementDescriptor rtaoBox = PanelSectionToggleHelpers.CreateCollapsibleContentGroup(
                rtaoToggle,
                container,
                BasisLocalization.Get("settings.graphics.rtao.title"),
                showGroupTitle: false);
            PanelElementDescriptor rtaoGroup = AddCard(rtaoBox);

            // Same fold, same reason as global illumination: these were fixed values on the renderer
            // feature, and moving one is how you find out which of them owns an artifact. The ray
            // start offsets matter more here than they look - avatars are traced as capsules rather
            // than as their real mesh, so a ray leaving a visible body surface can start inside that
            // body's capsule and report itself fully occluded.
            PanelSectionToggle rtaoAdvancedToggle = PanelSectionToggle.CreateNewEntry(rtaoBox.ContentParent);
            PanelElementDescriptor rtaoAdvanced = PanelSectionToggleHelpers.CreateCollapsibleContentGroup(
                rtaoAdvancedToggle,
                rtaoBox.ContentParent,
                BasisLocalization.TryGet("settings.smoothing.fine", out string fineTuning) ? fineTuning : BasisLocalization.Get("settings.graphics.rtao.advanced"),
                showGroupTitle: false);

            PanelToggle toggleRtao = PanelToggle.CreateNewEntry(rtaoGroup.ContentParent);
            toggleRtao.AssignBinding(BasisSettingsDefaults.UseRayTracedAmbientOcclusion);
            toggleRtao.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.rtao.title"));
            toggleRtao.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.enable.tooltip"));
            Describe(toggleRtao, "settings.graphics.rtao.enable.line");
            SettingsProviderBottleneckHints.Mark(toggleRtao, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownRtaoSolution = PanelDropdown.CreateNewEntry(rtaoGroup.ContentParent);
            dropdownRtaoSolution.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.rtao.solution"));
            dropdownRtaoSolution.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.solution.tooltip"));
            SettingsProvider.AssignLightingSolutionEntries(dropdownRtaoSolution, BasisLightingSolutions.HasUnityAmbientOcclusion, BasisSettingsDefaults.AmbientOcclusionSolution);
            SettingsProviderBottleneckHints.Mark(dropdownRtaoSolution, BasisFrameCostSide.Gpu);
            Action<bool> showUnityAo = SettingsProviderUnityLighting.BuildAmbientOcclusion(rtaoGroup.ContentParent, RebuildRtaoLayout);

            bool rtaoCanTrace = Basis.Rendering.RTAO.BasisRTAOContext.HardwareSupported;

            PanelDropdown dropdownRtaoMode = PanelDropdown.CreateNewEntry(rtaoGroup.ContentParent);
            dropdownRtaoMode.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.rtao.mode"));
            dropdownRtaoMode.Descriptor.SetTooltip(SettingsProvider.WithRayTracingNote(BasisLocalization.Get("settings.graphics.rtao.mode.tooltip"), rtaoCanTrace));
            Describe(dropdownRtaoMode, "settings.graphics.rtao.mode.line");
            dropdownRtaoMode.AssignLocalizedEntries(
                new List<string> { "Screen Space", "Ray Traced" },
                new List<string> { "settings.graphics.rtao.mode.screenSpace", "settings.graphics.rtao.mode.rayTraced" });
            dropdownRtaoMode.AssignBinding(BasisSettingsDefaults.RayTracedAmbientOcclusionMode);
            SettingsProviderBottleneckHints.Mark(dropdownRtaoMode, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownRtaoQuality = PanelDropdown.CreateNewEntry(rtaoGroup.ContentParent);
            dropdownRtaoQuality.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.rtao.quality"));
            dropdownRtaoQuality.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.quality.tooltip"));
            Describe(dropdownRtaoQuality, "settings.graphics.rtao.quality.line");
            dropdownRtaoQuality.AssignLocalizedEntries(
                new List<string> { "Low", "Medium", "High", "Ultra" },
                new List<string> { "settings.graphics.quality.low", "settings.graphics.quality.medium", "settings.graphics.quality.high", "settings.graphics.quality.ultra" });
            dropdownRtaoQuality.AssignBinding(BasisSettingsDefaults.RayTracedAmbientOcclusionQuality);
            SettingsProviderBottleneckHints.Mark(dropdownRtaoQuality, BasisFrameCostSide.Gpu);

            PanelSlider sliderRtaoIntensity = PanelSlider.CreateEntryAndBind(
                rtaoGroup.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.rtao.intensity"),
                    "",
                    BasisSettingsDefaults.RTAO_INTENSITY_MIN,
                    BasisSettingsDefaults.RTAO_INTENSITY_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.RayTracedAmbientOcclusionIntensity);
            sliderRtaoIntensity.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.intensity.tooltip"));
            Describe(sliderRtaoIntensity, "settings.graphics.rtao.intensity.line");

            PanelSlider sliderRtaoRadius = PanelSlider.CreateEntryAndBind(
                rtaoGroup.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.rtao.radius"),
                    "",
                    BasisSettingsDefaults.RTAO_RADIUS_MIN,
                    BasisSettingsDefaults.RTAO_RADIUS_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.RayTracedAmbientOcclusionRadius);
            sliderRtaoRadius.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.radius.tooltip"));
            Describe(sliderRtaoRadius, "settings.graphics.rtao.radius.line");
            SettingsProviderBottleneckHints.Mark(sliderRtaoRadius, BasisFrameCostSide.Gpu);

            SettingsProvider.AddDeveloperGizmoToggle(rtaoGroup.ContentParent, "settings.developer.avatarProxy", BasisSettingsDefaults.GizmoAvatarProxy);


            PanelDropdown dropdownRtaoApply = PanelDropdown.CreateNewEntry(rtaoAdvanced.ContentParent);
            dropdownRtaoApply.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.rtao.apply"));
            dropdownRtaoApply.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.apply.tooltip"));
            dropdownRtaoApply.AssignLocalizedEntries(
                new List<string> { "Lighting", "Final Image" },
                new List<string> { "settings.graphics.rtao.apply.lighting", "settings.graphics.rtao.apply.finalImage" });
            dropdownRtaoApply.AssignBinding(BasisSettingsDefaults.RayTracedAmbientOcclusionApply);

            PanelDropdown dropdownRtaoDenoise = PanelDropdown.CreateNewEntry(rtaoAdvanced.ContentParent);
            dropdownRtaoDenoise.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.rtao.denoise"));
            dropdownRtaoDenoise.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.denoise.tooltip"));
            dropdownRtaoDenoise.AssignLocalizedEntries(
                new List<string> { "Off", "Standard", "High", "Maximum" },
                new List<string> { "ui.option.off", "settings.graphics.rtao.denoise.standard", "settings.graphics.rtao.denoise.high", "settings.graphics.rtao.denoise.maximum" });
            dropdownRtaoDenoise.AssignBinding(BasisSettingsDefaults.RayTracedAmbientOcclusionDenoise);
            SettingsProviderBottleneckHints.Mark(dropdownRtaoDenoise, BasisFrameCostSide.Gpu);

            PanelSlider sliderRtaoDirect = PanelSlider.CreateEntryAndBind(
                rtaoAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.rtao.directStrength"),
                    "",
                    BasisSettingsDefaults.RTAO_DIRECT_STRENGTH_MIN,
                    BasisSettingsDefaults.RTAO_DIRECT_STRENGTH_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.RayTracedAmbientOcclusionDirectStrength);
            sliderRtaoDirect.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.directStrength.tooltip"));

            PanelToggle toggleRtaoOtherCameras = PanelToggle.CreateNewEntry(rtaoAdvanced.ContentParent);
            toggleRtaoOtherCameras.AssignBinding(BasisSettingsDefaults.RayTracedAmbientOcclusionOtherCameras);
            toggleRtaoOtherCameras.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.rtao.otherCameras"));
            toggleRtaoOtherCameras.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.otherCameras.tooltip"));
            SettingsProviderBottleneckHints.Mark(toggleRtaoOtherCameras, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownRtaoLayers = PanelDropdown.CreateNewEntry(rtaoAdvanced.ContentParent);
            dropdownRtaoLayers.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.rtao.layers"));
            dropdownRtaoLayers.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.layers.tooltip"));
            dropdownRtaoLayers.AssignLocalizedEntries(
                new List<string> { "Avatars", "World", "World And Avatars" },
                new List<string> { "settings.graphics.rtao.layers.avatars", "settings.graphics.rtao.layers.world", "settings.graphics.rtao.layers.worldAndAvatars" });
            dropdownRtaoLayers.AssignBinding(BasisSettingsDefaults.RayTracedAmbientOcclusionLayers);
            SettingsProviderBottleneckHints.Mark(dropdownRtaoLayers, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownRtaoSkinned = PanelDropdown.CreateNewEntry(rtaoAdvanced.ContentParent);
            dropdownRtaoSkinned.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.rtao.skinned"));
            dropdownRtaoSkinned.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.skinned.tooltip"));
            dropdownRtaoSkinned.AssignLocalizedEntries(
                new List<string> { "Off", "Proxy" },
                new List<string> { "settings.graphics.rtao.skinned.off", "settings.graphics.rtao.skinned.proxy" });
            dropdownRtaoSkinned.AssignBinding(BasisSettingsDefaults.RayTracedAmbientOcclusionSkinnedMeshes);
            SettingsProviderBottleneckHints.Mark(dropdownRtaoSkinned, BasisFrameCostSide.Cpu);

            PanelSlider sliderRtaoNormalBias = PanelSlider.CreateEntryAndBind(
                rtaoAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.rtao.normalBias"),
                    "",
                    BasisSettingsDefaults.RTAO_NORMAL_BIAS_MIN,
                    BasisSettingsDefaults.RTAO_NORMAL_BIAS_MAX,
                    false, 3, ValueDisplayMode.Raw),
                BasisSettingsDefaults.RayTracedAmbientOcclusionNormalBias);
            sliderRtaoNormalBias.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.normalBias.tooltip"));

            PanelSlider sliderRtaoDistanceBias = PanelSlider.CreateEntryAndBind(
                rtaoAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.rtao.distanceBias"),
                    "",
                    BasisSettingsDefaults.RTAO_DISTANCE_BIAS_MIN,
                    BasisSettingsDefaults.RTAO_DISTANCE_BIAS_MAX,
                    false, 4, ValueDisplayMode.Raw),
                BasisSettingsDefaults.RayTracedAmbientOcclusionDistanceBias);
            sliderRtaoDistanceBias.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.distanceBias.tooltip"));

            PanelSlider sliderRtaoFalloff = PanelSlider.CreateEntryAndBind(
                rtaoAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.rtao.falloff"),
                    "",
                    BasisSettingsDefaults.RTAO_FALLOFF_MIN,
                    BasisSettingsDefaults.RTAO_FALLOFF_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.RayTracedAmbientOcclusionFalloff);
            sliderRtaoFalloff.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.falloff.tooltip"));

            PanelSlider sliderRtaoPower = PanelSlider.CreateEntryAndBind(
                rtaoAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.rtao.power"),
                    "",
                    BasisSettingsDefaults.RTAO_POWER_MIN,
                    BasisSettingsDefaults.RTAO_POWER_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.RayTracedAmbientOcclusionPower);
            sliderRtaoPower.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.power.tooltip"));

            PanelSlider sliderRtaoFadeStart = PanelSlider.CreateEntryAndBind(
                rtaoAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.rtao.fadeStart"),
                    "",
                    BasisSettingsDefaults.RTAO_FADE_MIN,
                    BasisSettingsDefaults.RTAO_FADE_MAX,
                    false, 0, ValueDisplayMode.Raw),
                BasisSettingsDefaults.RayTracedAmbientOcclusionFadeStart);
            sliderRtaoFadeStart.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.fadeStart.tooltip"));

            PanelSlider sliderRtaoFadeEnd = PanelSlider.CreateEntryAndBind(
                rtaoAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.rtao.fadeEnd"),
                    "",
                    BasisSettingsDefaults.RTAO_FADE_MIN,
                    BasisSettingsDefaults.RTAO_FADE_MAX,
                    false, 0, ValueDisplayMode.Raw),
                BasisSettingsDefaults.RayTracedAmbientOcclusionFadeEnd);
            sliderRtaoFadeEnd.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.fadeEnd.tooltip"));

            PanelSlider sliderRtaoSpecularRelief = PanelSlider.CreateEntryAndBind(
                rtaoAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.rtao.specularRelief"),
                    "",
                    BasisSettingsDefaults.RTAO_SPECULAR_RELIEF_MIN,
                    BasisSettingsDefaults.RTAO_SPECULAR_RELIEF_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.RayTracedAmbientOcclusionSpecularRelief);
            sliderRtaoSpecularRelief.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.rtao.specularRelief.tooltip"));

            PanelSectionToggleHelpers.FinalizeCollapsibleGroup(rtaoAdvancedToggle, rtaoAdvanced, false,
                _ => RebuildRtaoLayout());

            void SetRtaoRowsActive(bool val)
            {
                bool basis = val && !BasisLightingSolutions.PicksUnityAmbientOcclusion(dropdownRtaoSolution.Value);
                showUnityAo(val && !basis);
                bool tracesGeometry = basis && rtaoCanTrace && Basis.Rendering.RTAO.BasisRTAOTracing.IsRayTraced(
                    Basis.Rendering.RTAO.BasisRTAOTracing.Resolve(Basis.Rendering.RTAO.BasisRTAOSettingsMap.ReadMode(dropdownRtaoMode.Value)));
                dropdownRtaoSolution.Descriptor.SetActive(val && BasisLightingSolutions.HasUnityAmbientOcclusion);
                dropdownRtaoMode.Descriptor.SetActive(basis);
                dropdownRtaoQuality.Descriptor.SetActive(basis);
                sliderRtaoIntensity.Descriptor.SetActive(basis);
                sliderRtaoRadius.Descriptor.SetActive(basis);
                dropdownRtaoApply.Descriptor.SetActive(basis);
                dropdownRtaoDenoise.Descriptor.SetActive(basis);
                // Occlusion On Direct Light only means anything on the lighting path; the final image
                // multiply dims everything by definition.
                bool throughLighting = basis && dropdownRtaoApply.Value != "Final Image";
                sliderRtaoDirect.Descriptor.SetActive(throughLighting);
                toggleRtaoOtherCameras.Descriptor.SetActive(basis);
                // Both describe the acceleration structure, which only the traced path builds. On the
                // screen space estimator there is no structure for either to fill or filter, and a GPU
                // that cannot trace runs the estimator whatever the mode row says, so tracesGeometry -
                // not the dropdown alone - is what decides these.
                dropdownRtaoLayers.Descriptor.SetActive(tracesGeometry);
                dropdownRtaoSkinned.Descriptor.SetActive(tracesGeometry);

                // The fold goes with the effect, so switching occlusion off does not leave a section
                // header standing over nothing.
                PanelSectionToggleHelpers.SetSectionVisible(rtaoAdvancedToggle, rtaoAdvanced, basis);

                // Falloff, contrast, the distance fade and the gloss relief shape the result whichever
                // way it was gathered, so they stay for the screen space estimator too.
                sliderRtaoFalloff.Descriptor.SetActive(basis);
                sliderRtaoPower.Descriptor.SetActive(basis);
                sliderRtaoFadeStart.Descriptor.SetActive(basis);
                sliderRtaoFadeEnd.Descriptor.SetActive(basis);
                sliderRtaoSpecularRelief.Descriptor.SetActive(basis);

                // The ray start offsets only exist where there are rays. The screen space estimator
                // marches the depth buffer and has no origin to push off a surface.
                sliderRtaoNormalBias.Descriptor.SetActive(tracesGeometry);
                sliderRtaoDistanceBias.Descriptor.SetActive(tracesGeometry);
            }

            // The card first, then from the innermost open box up to the page.
            void RebuildRtaoLayout()
            {
                PanelElementDescriptor.RebuildLayoutChain(rtaoGroup.ContentParent, rtaoGroup.rectTransform);
                PanelElementDescriptor.RebuildLayoutChain(rtaoAdvanced.gameObject.activeInHierarchy ? rtaoAdvanced.ContentParent : rtaoBox.ContentParent, page);
            }

            SetRtaoRowsActive(toggleRtao.Value);
            dropdownRtaoSolution.OnValueChanged += (_) =>
            {
                SetRtaoRowsActive(toggleRtao.Value);
                RebuildRtaoLayout();
            };
            dropdownRtaoApply.OnValueChanged += (_) =>
            {
                SetRtaoRowsActive(toggleRtao.Value);
                RebuildRtaoLayout();
            };
            dropdownRtaoMode.OnValueChanged += (_) =>
            {
                SetRtaoRowsActive(toggleRtao.Value);
                RebuildRtaoLayout();
            };
            toggleRtao.OnValueChanged += (val) =>
            {
                SetRtaoRowsActive(val);
                RebuildRtaoLayout();
            };

            PanelSectionToggleHelpers.FinalizeCollapsibleGroup(rtaoToggle, rtaoBox, false,
                _ => RebuildRtaoLayout());
        }

        private static void BuildDeveloperRows(RectTransform container, RectTransform page)
        {
            PanelToggle toggleRtaoDebug = PanelToggle.CreateNewEntry(container);
            toggleRtaoDebug.Descriptor.SetTitle(BasisLocalization.Get("settings.developer.rtaoDebug"));
            toggleRtaoDebug.Descriptor.SetTooltip(BasisLocalization.Get("settings.developer.rtaoDebug.tooltip"));
            toggleRtaoDebug.AssignBinding(BasisSettingsDefaults.DevRtaoDebugView);

            PanelDropdown dropdownRtaoStage = PanelDropdown.CreateNewEntry(container);
            dropdownRtaoStage.Descriptor.SetTitle(BasisLocalization.Get("settings.developer.rtaoStage"));
            dropdownRtaoStage.Descriptor.SetTooltip(BasisLocalization.Get("settings.developer.rtaoStage.tooltip"));
            dropdownRtaoStage.AssignLocalizedEntries(
                new List<string> { "Final", "Raw", "Temporal", "Denoised", "Position", "Normal" },
                new List<string>
                {
                    "settings.developer.rtaoStage.final", "settings.developer.rtaoStage.raw",
                    "settings.developer.rtaoStage.temporal", "settings.developer.rtaoStage.denoised",
                    "settings.developer.rtaoStage.position", "settings.developer.rtaoStage.normal"
                });
            dropdownRtaoStage.AssignBinding(BasisSettingsDefaults.DevRtaoDebugStage);
        }
    }
}
#endif
