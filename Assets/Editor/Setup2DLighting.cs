using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.Universal;

public class Setup2DLightingAuto
{
    public static void Execute()
    {
        string scenePath = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";
        var scene = EditorSceneManager.OpenScene(scenePath);

        // Find all SpriteRenderers
        SpriteRenderer[] renderers = Object.FindObjectsOfType<SpriteRenderer>();
        
        Material litMaterial = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        if (litMaterial == null) {
            Debug.LogError("Could not find Sprite-Lit-Default.mat!");
        }

        foreach (var r in renderers)
        {
            if (litMaterial != null) r.material = litMaterial;
        }

        // Add Global Light 2D if none exists
        Light2D[] lights = Object.FindObjectsOfType<Light2D>();
        bool hasGlobal = false;
        foreach (var l in lights) {
            if (l.lightType == Light2D.LightType.Global) {
                hasGlobal = true; break;
            }
        }

        if (!hasGlobal) {
            GameObject globalLightObj = new GameObject("Global Light 2D");
            Light2D globalLight = globalLightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.8f, 0.8f, 0.9f); // Bright ambient
            globalLight.intensity = 0.6f;
            Debug.Log("Added Global Light 2D");
        }

        // Add Point Light 2D to Player
        GameObject player = GameObject.Find("Player") ?? GameObject.Find("boy_idle_sprite");
        if (player != null) {
            Light2D playerLight = player.GetComponentInChildren<Light2D>();
            if (playerLight == null) {
                GameObject pLightObj = new GameObject("Point Light 2D Player");
                pLightObj.transform.SetParent(player.transform);
                pLightObj.transform.localPosition = new Vector3(0, 0.5f, -0.5f);
                Light2D pointLight = pLightObj.AddComponent<Light2D>();
                pointLight.lightType = Light2D.LightType.Point;
                pointLight.color = new Color(1f, 0.8f, 0.6f);
                pointLight.intensity = 1.2f;
                pointLight.pointLightOuterRadius = 4f;
                Debug.Log("Added Point Light 2D to Player");
            }
        }
        
        // Let's add point lights to the crystals too to make the normal maps pop
        var allObjs = Object.FindObjectsOfType<GameObject>();
        foreach (var obj in allObjs) {
            if (obj.name.ToLower().Contains("crystal")) {
                Light2D crystalLight = obj.GetComponentInChildren<Light2D>();
                if (crystalLight == null) {
                    GameObject pLightObj = new GameObject("Light 2D");
                    pLightObj.transform.SetParent(obj.transform);
                    pLightObj.transform.localPosition = new Vector3(0, 0, -1f);
                    Light2D pointLight = pLightObj.AddComponent<Light2D>();
                    pointLight.lightType = Light2D.LightType.Point;
                    pointLight.color = new Color(0.3f, 0.8f, 1f); // Cyan light
                    pointLight.intensity = 1.0f;
                    pointLight.pointLightOuterRadius = 3f;
                    Debug.Log("Added Point Light 2D to crystal: " + obj.name);
                }
            }
        }

        EditorSceneManager.SaveScene(scene);
        Debug.Log("2.5D Lighting Setup Script Ran successfully.");
        EditorApplication.Exit(0);
    }
}
