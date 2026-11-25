using UnityEditor;
using UnityEngine;

// Any FBX dropped into Assets/Models/<Hero>/ is imported as a Humanoid.
//  Character.fbx  = the skinned model (Mixamo: "FBX for Unity", "With Skin", T-pose)
//  <State>.fbx    = animation clips (Mixamo: "Without Skin", "In Place" ticked)
public class MixamoImport : AssetPostprocessor
{
    static readonly string[] Loops = { "Idle", "Run", "Sprint", "Block", "ZIdle", "ZRun", "MIdle", "MRun", "FastRun", "Dizzy" };

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Models/")) return;
        var mi = (ModelImporter)assetImporter;
        mi.animationType = ModelImporterAnimationType.Human;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        bool isCharacter = System.IO.Path.GetFileNameWithoutExtension(assetPath) == "Character";
        mi.importAnimation = !isCharacter;
        mi.materialImportMode = isCharacter ? ModelImporterMaterialImportMode.ImportStandard : ModelImporterMaterialImportMode.None;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        // Some Mixamo monsters (e.g. Mutant: fingerless left hand) defeat Unity's auto-mapper,
        // so map the standard mixamorig skeleton explicitly.
        if (isCharacter && assetPath.Contains("/Enemies/Brute/"))
        {
            var hd = mi.humanDescription;
            var list = new System.Collections.Generic.List<HumanBone>();
            foreach (var kv in Map)
                list.Add(new HumanBone { humanName = kv[0], boneName = "mixamorig:" + kv[1], limit = new HumanLimit { useDefaultValues = true } });
            hd.human = list.ToArray();
            mi.humanDescription = hd;
        }
    }

    static readonly string[][] Map =
    {
        new[]{"Hips","Hips"}, new[]{"Spine","Spine"}, new[]{"Chest","Spine1"}, new[]{"UpperChest","Spine2"},
        new[]{"Neck","Neck"}, new[]{"Head","Head"},
        new[]{"LeftShoulder","LeftShoulder"}, new[]{"LeftUpperArm","LeftArm"}, new[]{"LeftLowerArm","LeftForeArm"}, new[]{"LeftHand","LeftHand"},
        new[]{"RightShoulder","RightShoulder"}, new[]{"RightUpperArm","RightArm"}, new[]{"RightLowerArm","RightForeArm"}, new[]{"RightHand","RightHand"},
        new[]{"LeftUpperLeg","LeftUpLeg"}, new[]{"LeftLowerLeg","LeftLeg"}, new[]{"LeftFoot","LeftFoot"}, new[]{"LeftToes","LeftToeBase"},
        new[]{"RightUpperLeg","RightUpLeg"}, new[]{"RightLowerLeg","RightLeg"}, new[]{"RightFoot","RightFoot"}, new[]{"RightToes","RightToeBase"},
    };

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith("Assets/Models/")) return;
        var mi = (ModelImporter)assetImporter;
        string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool loop = System.Array.IndexOf(Loops, name) >= 0;
        var clips = mi.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.loopTime = loop;
            c.lockRootRotation = true; c.keepOriginalOrientation = true;
            c.lockRootHeightY = true; c.keepOriginalPositionY = true;
            c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
        }
        mi.clipAnimations = clips;
    }
}
