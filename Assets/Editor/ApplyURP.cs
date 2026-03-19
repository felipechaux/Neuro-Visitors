using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public class ApplyURPAuto2
{
    static ApplyURPAuto2()
    {
        EditorApplication.delayCall += Execute;
    }

    public static void Execute()
    {
        if (EditorPrefs.GetBool("ApplyURPDone_v2", false)) return;

        string path = "Assets/Settings/UniversalRP.asset";
        UniversalRenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
        
        if (urpAsset != null)
        {
            GraphicsSettings.defaultRenderPipeline = urpAsset;
            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            
            EditorPrefs.SetBool("ApplyURPDone_v2", true);
            Debug.Log("URP Asset automatically assigned to GraphicsSettings and QualitySettings.");
        }
        else
        {
            Debug.LogError("URP Asset not found at " + path);
        }
    }
}
