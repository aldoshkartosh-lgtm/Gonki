using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Gonki;

public static class GonkiAndroidBuild
{
    public static void Build()
    {
        EnsureScene();
        string output = "Build/Android/GONKI.apk";
        Directory.CreateDirectory("Build/Android");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/GONKI.unity" },
            locationPathName = output,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        PlayerSettings.productName = "GONKI";
        PlayerSettings.companyName = "GONKI Studio";
        PlayerSettings.applicationIdentifier = "com.gonki.streetracing";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.Android.minSdkVersion = Android最低Sdk();
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("GONKI Android build failed: " + report.summary.result);
        Debug.Log("GONKI APK created: " + output);
    }

    private static UnityEditor.Android.AndroidSdkVersions Android最低Sdk()
        => UnityEditor.Android.AndroidSdkVersions.AndroidApiLevelAuto;

    private static void EnsureScene()
    {
        if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.30f, 0.38f, 0.48f);
        RenderSettings.ambientEquatorColor = new Color(0.16f, 0.19f, 0.22f);
        RenderSettings.ambientGroundColor = new Color(0.055f, 0.065f, 0.07f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.11f, 0.15f, 0.19f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0035f;

        var sun = new GameObject("Sun", typeof(Light));
        var light = sun.GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.color = new Color(1f, 0.86f, 0.68f);
        sun.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

        MakeGround();
        MakeTrack();
        MakeCar();
        MakeCity();
        MakeCamera();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/GONKI.unity");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static Material Mat(string name, Color color, float metallic = 0f, float smoothness = 0.35f)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = name, color = color };
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    private static void MakeGround()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "World Ground";
        ground.transform.localScale = new Vector3(35f, 1f, 35f);
        ground.GetComponent<Renderer>().sharedMaterial = Mat("Asphalt Base", new Color(.12f,.15f,.17f));
    }

    private static void MakeTrack()
    {
        const int segments = 160;
        const float outerX = 48f, outerZ = 31f, innerX = 31f, innerZ = 15f;
        var vertices = new Vector3[segments * 2];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[segments * 6];
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            vertices[i * 2] = new Vector3(Mathf.Cos(a) * outerX, .08f, Mathf.Sin(a) * outerZ);
            vertices[i * 2 + 1] = new Vector3(Mathf.Cos(a) * innerX, .08f, Mathf.Sin(a) * innerZ);
            uv[i * 2] = new Vector2(i / (float)segments * 8f, 1f);
            uv[i * 2 + 1] = new Vector2(i / (float)segments * 8f, 0f);
            int n = (i + 1) % segments, t = i * 6;
            triangles[t] = i * 2; triangles[t+1] = n * 2; triangles[t+2] = i * 2 + 1;
            triangles[t+3] = i * 2 + 1; triangles[t+4] = n * 2; triangles[t+5] = n * 2 + 1;
        }
        var mesh = new Mesh { name = "Oval Circuit Mesh" };
        mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateNormals();
        var track = new GameObject("Race Circuit", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        track.GetComponent<MeshFilter>().sharedMesh = mesh;
        track.GetComponent<MeshRenderer>().sharedMaterial = Mat("Circuit Asphalt", new Color(.075f,.085f,.095f), .15f, .25f);
        track.GetComponent<MeshCollider>().sharedMesh = mesh;
        // Infield island and outer safety barriers.
        var island = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        island.name = "Infield"; island.transform.position = new Vector3(0f, -.02f, 0f);
        island.transform.localScale = new Vector3(61f, .08f, 29f);
        island.GetComponent<Renderer>().sharedMaterial = Mat("Infield Grass", new Color(.12f,.22f,.13f));
        island.GetComponent<Collider>().enabled = false;
        MakeBarrier(40f, 24f, 160, 1.1f);
        MakeBarrier(54f, 36f, 160, 1.1f);
    }

    private static void MakeBarrier(float rx, float rz, int count, float height)
    {
        var material = Mat("Concrete Barrier", new Color(.32f,.36f,.39f), .15f, .25f);
        for (int i = 0; i < count; i += 2)
        {
            float a = i * Mathf.PI * 2f / count;
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Track Barrier";
            block.transform.position = new Vector3(Mathf.Cos(a)*rx, height*.5f, Mathf.Sin(a)*rz);
            block.transform.localScale = new Vector3(2.2f, height, .45f);
            block.transform.rotation = Quaternion.Euler(0f, -a*Mathf.Rad2Deg, 0f);
            block.GetComponent<Renderer>().sharedMaterial = material;
        }
    }

    private static void MakeCar()
    {
        var car = new GameObject("Player Car");
        car.transform.position = new Vector3(0f, 1.1f, 22f);
        car.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var rb = car.AddComponent<Rigidbody>();
        rb.mass = 1350f; rb.linearDamping = .025f; rb.angularDamping = 1.8f;
        car.AddComponent<GonkiCarController>();
        var bodyMat = Mat("Prototype Racing Lime", new Color(.66f,.9f,.12f), .72f, .82f);
        var glassMat = Mat("Dark Glass", new Color(.025f,.055f,.075f), .5f, .9f);
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body"; body.transform.SetParent(car.transform, false);
        body.transform.localScale = new Vector3(2f,.48f,4.2f);
        body.GetComponent<Renderer>().sharedMaterial = bodyMat;
        Object.DestroyImmediate(body.GetComponent<Collider>());
        var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cabin.name = "Cabin"; cabin.transform.SetParent(car.transform, false);
        cabin.transform.localPosition = new Vector3(0f,.43f,-.25f);
        cabin.transform.localScale = new Vector3(1.55f,.62f,1.95f);
        cabin.GetComponent<Renderer>().sharedMaterial = glassMat;
        Object.DestroyImmediate(cabin.GetComponent<Collider>());
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "Wheel"; wheel.transform.SetParent(car.transform, false);
            wheel.transform.localPosition = new Vector3(x*1.02f,-.02f,z*1.35f);
            wheel.transform.localRotation = Quaternion.Euler(0f,0f,90f);
            wheel.transform.localScale = new Vector3(.42f,.16f,.42f);
            wheel.GetComponent<Renderer>().sharedMaterial = Mat("Tire Rubber", new Color(.018f,.02f,.022f));
            Object.DestroyImmediate(wheel.GetComponent<Collider>());
        }
        var collider = car.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f,.05f,0f);
        collider.size = new Vector3(1.9f,.7f,4.1f);
    }

    private static void MakeCity()
    {
        var buildingMat = Mat("City Concrete", new Color(.19f,.24f,.29f), .15f, .35f);
        var windowMat = Mat("Blue Glass", new Color(.12f,.25f,.34f), .45f, .8f);
        for (int i = 0; i < 32; i++)
        {
            float a = i * Mathf.PI * 2f / 32f;
            float radius = 61f + (i % 4) * 7f;
            float h = 9f + (i * 13 % 28);
            var building = GameObject.CreatePrimitive(PrimitiveType.Cube);
            building.name = "City Building";
            building.transform.position = new Vector3(Mathf.Cos(a)*radius,h*.5f,Mathf.Sin(a)*radius);
            building.transform.localScale = new Vector3(8f,h,8f);
            building.transform.rotation = Quaternion.Euler(0f,-a*Mathf.Rad2Deg,0f);
            building.GetComponent<Renderer>().sharedMaterial = buildingMat;
        }
    }

    private static void MakeCamera()
    {
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(GonkiChaseCamera));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f,5.5f,12f);
        cameraObject.GetComponent<Camera>().fieldOfView = 62f;
        cameraObject.GetComponent<GonkiChaseCamera>().SetTarget(GameObject.Find("Player Car").transform);
    }
}
