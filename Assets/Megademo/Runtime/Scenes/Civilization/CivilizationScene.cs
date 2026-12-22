using System.Collections; using UnityEngine;
namespace Megademo { public sealed class CivilizationScene : DemoScene { public override int Chapter => 3; protected override IEnumerator Build() { yield break; } public override void Evaluate(double t) { } public override CameraPose GetCamera(string n, double t) => new CameraPose(Vector3.zero, Vector3.forward); } }
