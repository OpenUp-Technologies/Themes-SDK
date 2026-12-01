using System;
using System.Collections.Generic;
using System.Linq;
using OpenUp.Environment.Pathing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpenUp.Editor.EnvironmentsSdk
{
    public interface ISceneRule
    {
        void Validate(GameObject[] rootObjects);
        bool Passed { get; }
        bool IsWarning { get; }
        string Message { get; }
    }

    public class MustHaveFloor : ISceneRule
    {
        public bool Passed { get; private set; }
        public bool IsWarning => false;
        public string Message => "At least one collider in the world should be marked as a floor. To mark it as a floor, add the `Floor` component to it.";
        
        public void Validate(GameObject[] rootObjects)
        {
            Passed = rootObjects.Any(ro => ro.GetComponentsInChildren<Floor>().Any());
        }
    }

    public class MustNotHaveCameras : ISceneRule
    {
        public bool Passed { get; private set; }
        public bool IsWarning => false;
        public string Message => "Cameras in the scene can cause issues where they hijack the player cameras. Only cameras that use render textures are valid";
        
        public void Validate(GameObject[] rootObjects)
        {
            var cams = rootObjects.SelectMany(ro => ro.GetComponentsInChildren<Camera>());

            // Cameras are still valid if they use render textures, mimicking mirrors or security cameras, for example 
            Passed = cams.All(cam => cam.targetTexture);
        }
    }
    
    public class SceneValidation
    {
        private readonly IReadOnlyList<ISceneRule> rules = new List<ISceneRule>
        {
            new MustHaveFloor(),
            new MustNotHaveCameras(),
        };
        
        public IEnumerable<ISceneRule> BrokenRules => rules.Where(r => !r.Passed);
        public bool HasErrors => BrokenRules.Any(r => !r.IsWarning);

        public void Run(SceneAsset scene)
        {
            var scn = SceneManager.GetActiveScene();
            var path = AssetDatabase.GetAssetOrScenePath(scene);
            
            if (path != scn.path)
                throw new Exception("Scene validation can only be run on the active scene");
                
            foreach (var rule in rules)
                rule.Validate(scn.GetRootGameObjects());
        }

        public void Run(GameObject gameObject)
        {
            foreach (var rule in rules)
                rule.Validate(new[] { gameObject });
        }
    }
}