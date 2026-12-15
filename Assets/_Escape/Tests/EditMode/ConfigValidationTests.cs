using Escape.Config;
using Escape.Validation;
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

        [Test]
        public void RequiredRef_PassesWhenAllRequiredFieldsAssigned()
        {
            GameObject host = new GameObject("Host");
            GameObject target = new GameObject("Target");
            try
            {
                ValidationFixture fixture = host.AddComponent<ValidationFixture>();
                fixture.SingleRef = target.transform;
                fixture.ArrayRefs = new[] { target.transform };

                Assert.DoesNotThrow(() => RequiredRef.Validate(fixture));
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void RequiredRef_ThrowsWhenReferenceMissingOrDestroyed()
        {
            GameObject host = new GameObject("Host");
            GameObject target = new GameObject("Target");
            try
            {
                ValidationFixture fixture = host.AddComponent<ValidationFixture>();
                fixture.ArrayRefs = new[] { host.transform };

                Assert.Throws<MissingReferenceException>(() => RequiredRef.Validate(fixture));

                fixture.SingleRef = target.transform;
                Object.DestroyImmediate(target);

                Assert.Throws<MissingReferenceException>(() => RequiredRef.Validate(fixture));
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void RequiredRef_ThrowsWhenRequiredArrayEmptyOrContainsNull()
        {
            GameObject host = new GameObject("Host");
            try
            {
                ValidationFixture fixture = host.AddComponent<ValidationFixture>();
                fixture.SingleRef = host.transform;
                fixture.ArrayRefs = new Transform[0];

                Assert.Throws<MissingReferenceException>(() => RequiredRef.Validate(fixture));

                fixture.ArrayRefs = new Transform[] { null };

                Assert.Throws<MissingReferenceException>(() => RequiredRef.Validate(fixture));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        private sealed class ValidationFixture : MonoBehaviour
        {
            [RequiredField]
            public Transform SingleRef;

            [RequiredField]
            public Transform[] ArrayRefs;
        }
    }
}
