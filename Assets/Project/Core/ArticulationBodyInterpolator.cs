using System.Collections.Generic;
using UnityEngine;

public class ArticulationBodyInterpolator : MonoBehaviour {
	private class InterpolatedBody { public Transform transform; public Vector3 last, current; }
	private static readonly Dictionary<ArticulationBody, InterpolatedBody> bodies = new();

	public static void Register(ArticulationBody ab, Transform interpolated) { 
		bodies.Add(ab, new() { 
				transform = interpolated, 
				last = ab.transform.position, 
				current = ab.transform.position 
				}); 
	}

	void Update() {
		foreach (var inter in bodies.Values) {
			float alpha = (Time.time - Time.fixedTime) / Time.fixedDeltaTime;
			inter.transform.position = Vector3.Lerp(inter.last, inter.current, alpha);
		}
	}

	void FixedUpdate() {
		foreach (var (key, value) in bodies) {
			bodies[key].last = value.current;
			bodies[key].current = key.transform.position;
		}
	}
}
