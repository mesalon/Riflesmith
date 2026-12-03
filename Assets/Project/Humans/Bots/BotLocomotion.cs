using UnityEngine;
using Animancer;
using Pathfinding;

[System.Serializable] public class BotLocomotion {
	[SerializeField] LinearMixerTransition startMovement;
	[SerializeField] LinearMixerTransition walkForward;
	[SerializeField] AnimationClip idle, stop;
	[SerializeField] Animator animator;
	[SerializeField] float lookAhead;
	private Seeker seeker;
	private Path path;
	private AnimancerLayer lowerAnim;
	private CharacterController cc;
	private Nubot ctx;
	private Vector3 destination;
	private Vector3 moveDirection;
	private float pathProgress;
	private float pathLength;
	private float stoppingDistance;
	private int cornerIdx;

	public void Init(Nubot ctx) {
		this.ctx = ctx;
		cc = ctx.GetComponent<CharacterController>();
		seeker = ctx.GetComponent<Seeker>();
		lowerAnim = ctx.anim.Layers[0];
		lowerAnim.Play(idle);
		stoppingDistance = stop.averageSpeed.magnitude * stop.length;

		startMovement.Events.OnEnd += () => {
			lowerAnim.Play(walkForward, 0);
		};
	}


	public void Tick() {
		if (Input.GetMouseButtonDown(0) && Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out RaycastHit hit)) {
			MoveTo(hit.point);
		}

		if (lowerAnim.CurrentState == walkForward.State) {
			Vector3 point = Vector3.positiveInfinity;
			float remaining = lookAhead;
			for (int i = cornerIdx - 1; i < path.vectorPath.Count - 1; i++) {
				Debug.Log($"On index {i}, {remaining:f2} remaining");
				Vector3 pathDir = (path.vectorPath[i+1] - path.vectorPath[i]).normalized;
				Vector3 pointA = i == cornerIdx - 1 ? 
					path.vectorPath[i] + Vector3.Dot(pathDir, ctx.transform.position - path.vectorPath[i]) * pathDir :
					path.vectorPath[i];
				VRGizmos.Label(pointA, $"pointA, {i == cornerIdx - 1}");
				float segmentLength = (path.vectorPath[i+1] - pointA).magnitude;
				if (remaining < segmentLength) { point = pointA + pathDir * remaining; Debug.Log($"Can fit {pointA} + {pathDir} * {remaining} = {point}");}
				else { remaining -= segmentLength; }
			}
			VRGizmos.DrawAxis(point);
		}
	}

	private Vector3 GetPoint(float at) {
		Vector3 point = Vector3.positiveInfinity;
		if (path.vectorPath.Count < 2) { Debug.LogError($"GetPoint called with path length of {path.vectorPath.Count}"); return point; }
		float remaining = pathLength * Mathf.Clamp01(at);
		for (int i = 0; i < path.vectorPath.Count - 1; i++) {
			float segment = (path.vectorPath[i+1] - path.vectorPath[i]).magnitude;
			if (remaining - segment > 0) { remaining -= segment; } 
			else { point = Vector3.Lerp(path.vectorPath[i], path.vectorPath[i+1], remaining / segment); return point; }
		}
		Debug.LogError($"GetPoint at {at} never found the point.");
		return point;
	}

	private float GetAngleForCorner(int i) { // Returns the angle for the turn if the character is within the turning zone of the corner
		Vector3 corner = path.vectorPath[i];
		Vector3 toCorner = (corner - path.vectorPath[i-1]).normalized;
		Vector3 toNextCorner = (path.vectorPath[i+1] - corner).normalized;
		float angle = Vector3.SignedAngle(toCorner, toNextCorner, Vector3.up);
		float distance = GetDistanceForTurn(angle);
		Vector3 turnStart = corner - toCorner * distance;
		Vector3 turnEnd = corner + toNextCorner * distance;
		float dotStart = Vector3.Dot(toCorner, turnStart - ctx.transform.position);
		float dotEnd = Vector3.Dot(toNextCorner, turnEnd - ctx.transform.position);
		/*
			 VRGizmos.Label(turnStart, $"{i} start: {dotStart}");
			 VRGizmos.Label(turnEnd, $"{i} end: {dotEnd}");
			 VRGizmos.Label(corner, $"{i} dist: {distance}");
			 */
		if (dotStart < 0 && dotEnd > 0) { return angle; }
		else { return 0; }
	}

	private float GetDistanceForTurn(float angle) { // Still off by just a few degrees.. Perhaps this should just be a lookup table
		AnimationClip turn = (AnimationClip)(angle < 0 ? walkForward.Animations[0] : walkForward.Animations[2]);
		AnimationClip walk = (AnimationClip)walkForward.Animations[1];
		float blend = Mathf.Abs(angle / 180);
		float vx = ((1-blend) * walk.averageSpeed.x + blend * turn.averageSpeed.x) * animator.humanScale;
		float vz = ((1-blend) * walk.averageSpeed.z + blend * turn.averageSpeed.z) * animator.humanScale;
		float w = blend * turn.averageAngularSpeed;
		float rad = angle * Mathf.Deg2Rad;
		float x = (vx * Mathf.Sin(rad) + vz * (1 - Mathf.Cos(rad))) / w;
		float z = (vz * Mathf.Sin(rad) - vx * (1 - Mathf.Cos(rad))) / w;
		return z - x * Mathf.Cos(rad) / Mathf.Sin(rad);
	}

	public void MoveTo(Vector3 position) {
		if (destination != position) {
			seeker.StartPath(ctx.transform.position, position, OnPathComplete);
		}
	}

	private void OnPathComplete(Path p) {
		if (!p.error) { 
			path = p; 
			cornerIdx = 1;
			destination = path.vectorPath[^1];
			pathLength = 0;
			for (int i = 1; i < path.vectorPath.Count; i++) { pathLength += (path.vectorPath[i] - path.vectorPath[i-1]).magnitude; }
			Vector3 moveDir = (path.vectorPath[cornerIdx] - ctx.transform.position).FlattenY();
			float angle = Vector3.SignedAngle(ctx.transform.forward, moveDir, Vector3.up);
			Debug.Log($"Starting path at angle {angle}");
			lowerAnim.Play(startMovement, 0);
			startMovement.State.Parameter = angle;
		}
		else { Debug.Log($"Error occured during OnPathComplete ({p.error})"); }
	}

	[SerializeField] bool useCC;
	public void AnimatorMove(Animator anim) {
		if (useCC) {
			cc.Move(anim.deltaPosition);
			cc.transform.rotation *= anim.deltaRotation;
		} else {
			ctx.transform.position += anim.deltaPosition;
			ctx.transform.rotation *= anim.deltaRotation;
		}
	}
}
