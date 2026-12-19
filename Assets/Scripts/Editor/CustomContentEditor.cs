using SanAndreasUnity.CustomContent;
using UnityEditor;
using UnityEngine;

namespace SanAndreasUnity.CustomContent.Editor
{
    /// <summary>
    /// Menu tao asset dinh nghia xe/vu khi custom va gan Manager vao scene.
    /// Chi compile trong Editor (nam trong thu muc Editor).
    /// </summary>
    public static class CustomContentEditor
    {
        const string RootFolder = "Assets/CustomContent";
        const string VehicleFolder = RootFolder + "/VehicleDefinitions";
        const string WeaponFolder = RootFolder + "/WeaponDefinitions";

        static void EnsureFolder(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                string parent = folder.Substring(0, folder.LastIndexOf('/'));
                string leaf = folder.Substring(folder.LastIndexOf('/') + 1);
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, leaf);
            }
        }

        static T CreateDefinition<T>(string folder, string fileName, string defaultDisplayName) where T : ScriptableObject
        {
            EnsureFolder(folder);
            string path = folder + "/" + fileName;
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorGUIUtility.PingObject(existing);
                Selection.activeObject = existing;
                return existing;
            }
            var def = ScriptableObject.CreateInstance<T>();
            if (def is CustomVehicleDefinition vehicleDef)
            {
                vehicleDef.displayName = defaultDisplayName;
            }
            else if (def is CustomWeaponDefinition weaponDef)
            {
                weaponDef.displayName = defaultDisplayName;
            }
            AssetDatabase.CreateAsset(def, path);
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(def);
            Selection.activeObject = def;
            return def;
        }

        [MenuItem("SanAndreasUnity/Custom Content/Create Vehicle Definition")]
        static void CreateVehicleDefinition()
        {
            CreateDefinition<CustomVehicleDefinition>(VehicleFolder, "NewCustomVehicle.asset", "My Custom Car");
        }

        [MenuItem("SanAndreasUnity/Custom Content/Create Weapon Definition")]
        static void CreateWeaponDefinition()
        {
            CreateDefinition<CustomWeaponDefinition>(WeaponFolder, "NewCustomWeapon.asset", "My Custom Weapon");
        }

        [MenuItem("SanAndreasUnity/Custom Content/Add Manager To Scene")]
        static void AddManagerToScene()
        {
            if (Object.FindObjectOfType<CustomContentManager>() != null)
            {
                EditorUtility.DisplayDialog("Custom Content", "Scene da co CustomContentManager.", "OK");
                return;
            }
            var go = new GameObject("CustomContentManager");
            go.AddComponent<CustomContentManager>();
            Undo.RegisterCreatedObjectUndo(go, "Add CustomContentManager");
            Selection.activeGameObject = go;
        }
    }
}
