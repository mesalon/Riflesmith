using Animancer;
using UnityEngine;

public class AnimatorTest : MonoBehaviour {
	[SerializeField] LinearMixerTransition tran;
	private AnimancerComponent anim;

	void Awake() {
		anim = GetComponent<AnimancerComponent>();
		anim.Play(tran, 0);
		Debug.Log($"anim: {anim.Animator.humanScale}");
	}

	private int i;
	void Update() {
		tran.State.Parameter = i * 45 - 180;
		if (i < Mathf.FloorToInt(Time.time)) {
			Debug.Log($"Angle {i * 45 - 180}: {transform.position}, {transform.rotation.eulerAngles}");
			transform.Reset();
			i++;
		}
	}
}
