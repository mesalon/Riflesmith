using System;
using System.Collections.Generic;
using UnityEngine;

public class PhysicsSceneExtended
{
    private PhysicsScene m_Scene;
    private float m_SimulatedTime;
    private float m_LastSimulationTime;
    private readonly List<InterpolatedBody> m_InterpolatedBodies = new List<InterpolatedBody>(); // Always sorted based on hierarchy depth

    public PhysicsScene SceneHandle => m_Scene;
    public float SimulatedTime => m_SimulatedTime;
    public float LastSimulationTime => m_LastSimulationTime;

    public PhysicsSceneExtended(PhysicsScene physicsScene)
    {
        m_Scene = physicsScene;
        m_SimulatedTime = 0f;
        m_LastSimulationTime = 0f;
    }

    public void Simulate(float dt)
    {
        UpdateTime(dt);
        m_Scene.Simulate(dt);
    }

    public void UpdateTime(float dt)
    {
        m_SimulatedTime += dt;
        m_LastSimulationTime = dt;
    }

    public void StoreInterpolateBodyTransforms()
    {
        for (int i = 0; i < m_InterpolatedBodies.Count; i++)
            m_InterpolatedBodies[i].UpdatePose();
    }

    public void InterpolateBodies(float currentTime)
    {
        float unsimulatedTime = currentTime - m_SimulatedTime;
        var interpolationTime = Mathf.Clamp01(unsimulatedTime / m_LastSimulationTime);
        var extrapolationTime = unsimulatedTime;

        for (int i = 0; i < m_InterpolatedBodies.Count; i++)
        {
            Vector3 p;
            Quaternion q;

            ArticulationBody rb = m_InterpolatedBodies[i].Rigidbody;
            var interpolation = m_InterpolatedBodies[i].Interpolation;

            if (interpolation == RigidbodyInterpolation.Interpolate)
            {
                m_InterpolatedBodies[i].GetInterpolated(interpolationTime, out p, out q);
            }
            else if (interpolation == RigidbodyInterpolation.Extrapolate)
            {
                m_InterpolatedBodies[i].GetExtrapolated(extrapolationTime, out p, out q);
            }
            else
                throw new Exception();

            rb.transform.SetPositionAndRotation(p, q);
        }
    }

    public void AddInterpolatedArticulationBody(ArticulationBody rigidbody, RigidbodyInterpolation interpolation)
    {
        m_InterpolatedBodies.BinaryInsert(new InterpolatedBody(rigidbody, interpolation));
    }

    public void ClearInterpolatedRigidbodies()
    {
        m_InterpolatedBodies.Clear();
    }

    private class InterpolatedBody : IComparable<InterpolatedBody>
    {
        private readonly int m_HierarchyDepth;
        private readonly ArticulationBody m_Rigidbody;
        private readonly RigidbodyInterpolation m_Interpolation;
        private Vector3 m_P0;
        private Quaternion m_Q0;
        private Vector3 m_P1;
        private Quaternion m_Q1;

        public ArticulationBody Rigidbody => m_Rigidbody;
        public RigidbodyInterpolation Interpolation => m_Interpolation;

        public InterpolatedBody(ArticulationBody articulation, RigidbodyInterpolation interpolation)
        {
            m_HierarchyDepth = articulation.transform.GetDepth();
            m_Rigidbody = articulation;
            m_Interpolation = interpolation;
            m_P0 = articulation.transform.position;
            m_Q0 = articulation.transform.rotation;
            m_P1 = m_P0;
            m_Q1 = m_Q0;
        }

        public void UpdatePose()
        {
            m_P0 = m_P1;
            m_Q0 = m_Q1;
            m_P1 = m_Rigidbody.transform.position;
            m_Q1 = m_Rigidbody.transform.rotation;
        }

        public void GetInterpolated(float t, out Vector3 p, out Quaternion q)
        {
            // You can't replace p1 with transform.position
            // because you'll read it back the next update and the algorythm will fail
            p = Vector3.Lerp(m_P0, m_P1, t);
            q = Quaternion.Slerp(m_Q0, m_Q1, t);
        }

        public void GetExtrapolated(float t, out Vector3 p, out Quaternion q)
        {
            p = m_P1 + m_Rigidbody.linearVelocity * t;
            q = AngularVelocityToQuaternion(m_Rigidbody.angularVelocity, t) * m_Q1;
        }

        private static Quaternion AngularVelocityToQuaternion(Vector3 axis, float deltaTime)
        {
            float w = axis.magnitude;
            if (w > Vector3.kEpsilon)
            {
                float v = deltaTime * w * 0.5f;
                float q = Mathf.Cos(v);
                float s = Mathf.Sin(v) / w;

                Quaternion integrated;
                integrated.w = q;
                integrated.x = s * axis.x;
                integrated.y = s * axis.y;
                integrated.z = s * axis.z;

                return integrated.normalized;
            }
            else
            {
                return Quaternion.identity;
            }
        }

        public int CompareTo(InterpolatedBody other)
        {
            return m_HierarchyDepth.CompareTo(other.m_HierarchyDepth);
        }
    }
}

public static class TransformExtensions
{
    public static int GetDepth(this Transform transform)
    {
        int depth = 0;
        var parent = transform.parent;

        while (parent)
        {
            depth++;
            parent = parent.parent;
        }

        return depth;
    }
}

public static class ListExtensions
{
    public static void BinaryInsert<T>(this List<T> list, T value) where T : IComparable<T>
    {
        var index = _GetBinaryInsertIndex<T>(list, list.Count, value);
        list.Insert(index, value);
    }

    private static int _GetBinaryInsertIndex<T>(List<T> list, int n, T value) where T : IComparable<T>
    {
        int mid = 0;
        int left;
        int right;
        int eq = 0;

        if (list == null || n == 0)
            return 0;

        left = 0;
        right = n;

        while (left < right)
        {
            mid = (left + right) / 2;

            eq = value.CompareTo(list[mid]);

            if (eq < 0)
                right = mid;
            else if (eq > 0)
                left = mid + 1;
            else
                break;
        }

        if (eq > 0)
            mid++;

        return mid;
    }
}
