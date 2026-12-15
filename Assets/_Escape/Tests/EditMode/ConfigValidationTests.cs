using Escape.Config;
using NUnit.Framework;
using UnityEngine;

namespace Escape.Tests
{
    public class ConfigValidationTests
    {
        [Test]
        public void DefaultPlayerConfig_IsValidAndBuildsCoreConfig()
        {
            PlayerConfig config = ScriptableObject.CreateInstance<PlayerConfig>();
            try
            {
                Assert.IsTrue(config.IsValid());
                Assert.AreEqual(config.CoyoteTime, config.ToCoreConfig().CoyoteTime, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void DefaultCameraConfig_IsValid()
        {
            CameraConfig config = ScriptableObject.CreateInstance<CameraConfig>();
            try
            {
                Assert.IsTrue(config.IsValid());
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
