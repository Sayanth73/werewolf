using NUnit.Framework;
using UnityEngine;
using Werewolf.Phase01;

public sealed class StandingEyeHeightTests
{
    // Plugin04 §5: keep rotation in place and the first-person targeting origin.
    [Test]
    public void StandingEyeReplacesSeatedOffsetAndRemainsStableWhenReconfigured()
    {
        var anchor = new GameObject("Seat");
        try
        {
            anchor.transform.position = new Vector3(4, 0, -5);
            var pivot = new GameObject("ViewPivot");
            pivot.transform.SetParent(anchor.transform, false);
            pivot.transform.localPosition = new Vector3(0, 1.48f, .16f);
            var view = pivot.AddComponent<SeatedView>();
            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(pivot.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            view.Configure(anchor.transform, camera.transform, null);
            for (var i = 0; i < 3; i++)
            {
                StandingDemo.SetEyeHeight(camera);
                view.SetOrientation(i * 90, 35);
                Assert.That(camera.transform.position.y, Is.EqualTo(1.63f).Within(.001f));
                Assert.That(camera.transform.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(camera.transform.position.x, Is.EqualTo(4).Within(.001f));
                Assert.That(camera.transform.position.z, Is.EqualTo(-4.9f).Within(.001f));
            }
        }
        finally { Object.DestroyImmediate(anchor); }
    }
}
