using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    // One 1024 spot and seven six-face point shadows at 256 fit in the 2048
    // atlas. Equal priorities would make URP downsample the flashlight too.
    public sealed class ForestShadowBudget : IProcessSceneWithReport
    {
        public int callbackOrder=>5;
        public void OnProcessScene(Scene scene,BuildReport report)
        {
            if(scene.name!="ForestGame")return;
            foreach(var root in scene.GetRootGameObjects())
            foreach(var light in root.GetComponentsInChildren<Light>(true))
            {
                if(light.type!=LightType.Point||light.shadows==LightShadows.None)continue;
                var data=light.GetUniversalAdditionalLightData();
                var settings=new SerializedObject(data);
                var tier=settings.FindProperty("m_AdditionalLightsShadowResolutionTier");
                if(tier==null||tier.intValue!=UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh)continue;
                tier.intValue=UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
