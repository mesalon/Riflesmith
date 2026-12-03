using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;
using UnityEngine.TextCore;
using UnityEngine.AddressableAssets;
using Animancer;
using Animancer.Editor;

public static class VRGizmos {
	private static List<Gizmo> gizmos;
	private static List<Gizmo> labels;
	private static Mesh line;
	private static Mesh cube;
	private static Mesh icosphere;
	private static Material gizmoMat, textMat;
	private static TMP_FontAsset font;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	public static void Init() {
		RenderPipelineManager.beginContextRendering -= OnBeforeRender;
		RenderPipelineManager.beginContextRendering += OnBeforeRender;
		RenderPipelineManager.beginCameraRendering -= OnCameraRender;
		RenderPipelineManager.beginCameraRendering += OnCameraRender;
		gizmos = new();
		labels = new();
		gizmoMat = new(Shader.Find("Custom/VRGizmo"));
		font = Addressables.LoadAssetAsync<TMP_FontAsset>("JetBrainsMono-Regular SDF").WaitForCompletion();
		textMat = new(Shader.Find("Custom/TextGizmo"));
		textMat.SetTexture("_MainTex", font.material.mainTexture);

		line = new() {
			vertices = new Vector3[] { new(0, 0, -0.5f), new(0, 0, 0.5f), },
		};
		line.SetIndices(new int[] { 0, 1 }, MeshTopology.Lines, 0);
		cube = new() {
			vertices = new Vector3[] {
				new(-0.5f, -0.5f, -0.5f), new(-0.5f, 0.5f, -0.5f), new(0.5f, 0.5f, -0.5f), new(0.5f, -0.5f, -0.5f), 
				new(-0.5f, -0.5f, 0.5f), new(-0.5f, 0.5f, 0.5f), new(0.5f, 0.5f, 0.5f), new(0.5f, -0.5f, 0.5f), 
			},
			triangles = new int[] {
				0, 1, 2,  0, 2, 3,
				7, 6, 5,  7, 5, 4,
				0, 4, 5,  0, 5, 1,
				3, 2, 6,  3, 6, 7,
				1, 5, 6,  1, 6, 2,
				0, 3, 7,  0, 7, 4
			},
		};
		float r = (1 + Mathf.Sqrt(5)) / 2;
		List<Vector3> icoVertices = new() {
			new Vector3(-1,  r,  0).normalized, new Vector3( 1,  r,  0).normalized, new Vector3(-1, -r,  0).normalized, new Vector3( 1, -r,  0).normalized,
			new Vector3( 0, -1,  r).normalized, new Vector3( 0,  1,  r).normalized, new Vector3( 0, -1, -r).normalized, new Vector3( 0,  1, -r).normalized,
			new Vector3( r,  0, -1).normalized, new Vector3( r,  0,  1).normalized, new Vector3(-r,  0, -1).normalized, new Vector3(-r,  0,  1).normalized,
		};
		List<int> icoTriangles = new() {
			0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
			1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
			3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
			4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1,
		};
		Dictionary<(int, int), int> midpoints = new();
		int FindMidpoint(int i, int j) {
			(int, int) edge = i < j ? (i, j) : (j, i);
			if (midpoints.TryGetValue(edge, out int midpoint)) {
				return midpoint;
			} else {
				int idx = icoVertices.Count;
				icoVertices.Add(((icoVertices[i] + icoVertices[j]) / 2).normalized);
				midpoints.Add(edge, idx);
				return idx;
			}
		}
		for (int subs = 0; subs < 3; subs++) {
			List<int> newTriangles = new(icoTriangles.Count * 4);
			for (int i = 0; i < icoTriangles.Count; i += 3) {
				int a = icoTriangles[i];
				int b = icoTriangles[i+1];
				int c = icoTriangles[i+2];
				int ab = FindMidpoint(a, b);
				int bc = FindMidpoint(b, c);
				int ca = FindMidpoint(c, a);
				newTriangles.AddRange(new[] { 
						a, ab, ca,
						ab, b, bc,
						ca, bc, c,
						ab, bc, ca,
						});
			}
			icoTriangles = newTriangles;
		}
		icosphere = new() { vertices = icoVertices.ToArray(), triangles = icoTriangles.ToArray(), };
	}

	private static void OnCameraRender(ScriptableRenderContext context, Camera camera) {
		for (int i = labels.Count - 1; i >= 0; i--) {
			Gizmo label = labels[i];
			Vector3 screenPos = camera.WorldToScreenPoint(label.position);
			float unitsPerPixel = 2 * screenPos.z * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad / 2) / camera.pixelHeight;
			Matrix4x4 matrix = Matrix4x4.TRS(label.position, camera.transform.rotation, new Vector3(300, 300, 1) * unitsPerPixel);
			Graphics.DrawMesh(label.mesh, matrix, textMat, 0, null, 0, label.props);
			if (Time.unscaledTime >= label.expiry) { 
				Object.Destroy(labels[i].mesh);
				labels.RemoveAt(i); 
			}
		}
	}

	static void OnBeforeRender(ScriptableRenderContext ctx, List<Camera> cams) {
		for (int i = gizmos.Count - 1; i >= 0; i--) {
			Gizmo gizmo = gizmos[i];
			if (gizmo.position.x.IsFinite() && gizmo.position.y.IsFinite() && gizmo.position.z.IsFinite()) {
				Graphics.DrawMesh(gizmo.mesh, Matrix4x4.TRS(gizmo.position, gizmo.rotation, gizmo.scale), gizmoMat, 0, null, 0, gizmo.props);
			}
			if (Time.unscaledTime >= gizmo.expiry) { gizmos.RemoveAt(i); }
		}
	}

	public static void DrawAxis(Vector3 position, float lifespan = 0) => DrawAxis(position, Quaternion.identity, 1, lifespan);
	public static void DrawAxis(Vector3 position, Quaternion rotation, float scale, float lifespan = 0) {
		DrawRay(position, rotation * Vector3.right * scale, Color.red, lifespan);
		DrawRay(position, rotation * Vector3.up * scale, Color.green, lifespan);
		DrawRay(position, rotation * Vector3.forward * scale, Color.blue, lifespan);
	}
	public static void DrawRay(Vector3 position, Vector3 direction, Color color = default, float lifespan = 0) =>
		DrawLine(position, position + direction, color, lifespan);
	public static void DrawLine(Vector3 from, Vector3 to, Color color = default, float lifespan = 0) =>
		Draw(line, (from + to) / 2, (to - from).sqrMagnitude > 0 ? Quaternion.LookRotation(to - from) : Quaternion.identity, new Vector3(1, 1, Vector3.Distance(from, to)), Ext.DefaultWhite(color), lifespan);
	public static void DrawCube(Vector3 position, Quaternion rotation, Vector3 scale, Color color = default, float lifespan = 0) =>
		Draw(cube, position, rotation, scale, Ext.DefaultWhite(color), lifespan);
	public static void DrawSphere(Vector3 position, Vector3 scale, Color color = default, float lifespan = 0) =>
		Draw(icosphere, position, Quaternion.identity, scale, Ext.DefaultWhite(color), lifespan);
	static void Draw(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, Color color, float lifespan) {
		MaterialPropertyBlock block = new();
		block.SetColor("_Color", color);
		gizmos.Add(new Gizmo() { 
				mesh = mesh,
				props = block,
				position = position,
				rotation = rotation,
				scale = scale,
				expiry = Time.unscaledTime + lifespan
				});
	}

	public static void Label(Vector3 position, string s, float lifespan = 0) {
		int stringLength = 0;
		for (int i = 0; i < s.Length; i++) { if (s[i] != '\n') stringLength++; }

		float scale = 1200;
		var vertices = new Vector3[stringLength * 4];
		var triangles = new int[stringLength * 6];
		var uv = new Vector2[stringLength * 4];
		Vector3 pos = Vector3.zero;
		int j = 0;
		for (int i = 0; i < stringLength; i++) {
			if (s[i] == '\n') {
				pos += Vector3.down * font.faceInfo.lineHeight / scale;
				pos.x = 0;
				j++;
			}
			font.characterLookupTable.TryGetValue(s[j], out TMP_Character ch);

			GlyphMetrics gl = ch.glyph.metrics;
			vertices[4 * i + 0] = pos + new Vector3(gl.horizontalBearingX, gl.horizontalBearingY, 0) / scale;
			vertices[4 * i + 1] = pos + new Vector3(gl.horizontalBearingX + gl.width, gl.horizontalBearingY, 0) / scale;
			vertices[4 * i + 2] = pos + new Vector3(gl.horizontalBearingX + gl.width, gl.horizontalBearingY - gl.height, 0) / scale;
			vertices[4 * i + 3] = pos + new Vector3(gl.horizontalBearingX, gl.horizontalBearingY - gl.height, 0) / scale;

			float width = font.atlasTexture.width;
			float height = font.atlasTexture.height;
			GlyphRect rect = ch.glyph.glyphRect;
			uv[4 * i + 0] = new(rect.x / width, (rect.y + rect.height) / height);
			uv[4 * i + 1] = new((rect.x + rect.width) / width, (rect.y + rect.height) / height);
			uv[4 * i + 2] = new((rect.x + rect.width) / width, rect.y / height);
			uv[4 * i + 3] = new(rect.x / width, rect.y / height);

			triangles[6 * i + 0] = 4 * i + 0;
			triangles[6 * i + 1] = 4 * i + 1;
			triangles[6 * i + 2] = 4 * i + 2;

			triangles[6 * i + 3] = 4 * i + 0;
			triangles[6 * i + 4] = 4 * i + 2;
			triangles[6 * i + 5] = 4 * i + 3;

			pos += new Vector3(gl.horizontalAdvance / scale, 0, 0);

			j++;
		}

		float heightOffset = (font.faceInfo.ascentLine + font.faceInfo.descentLine) / 2 / scale;
		for (int i = 0; i < vertices.Length; i++) {
			vertices[i].y -= heightOffset;
		}

		Mesh mesh = new() { vertices = vertices, triangles = triangles, uv = uv };
		labels.Add(new Gizmo() { 
				mesh = mesh,
				position = position,
				expiry = Time.unscaledTime + lifespan
				});
	}
}

public struct Gizmo {
	public Mesh mesh;
	public Vector3 position;
	public Quaternion rotation;
	public Vector3 scale;
	public MaterialPropertyBlock props;
	public float expiry;
}
