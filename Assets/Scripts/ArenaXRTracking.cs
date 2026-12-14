using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;

[RequireComponent(typeof(XROrigin))]
[DefaultExecutionOrder(200)]
public sealed class ArenaXRTracking : MonoBehaviour
{
    [SerializeField] private Transform leftController;
    [SerializeField] private Transform rightController;

    private static readonly int JointCount = XRHandJointID.EndMarker.ToIndex();
    private readonly List<XRHandSubsystem> handSubsystems = new();
    private readonly Transform[] leftJoints = new Transform[JointCount];
    private readonly Transform[] rightJoints = new Transform[JointCount];
    private Transform head;
    private Transform trackingSpace;
    private XRHandSubsystem hands;
    private Material jointMaterial;

    private void Awake()
    {
        head = GetComponent<XROrigin>().Camera.transform;
        trackingSpace = head.parent;
    }

    private void OnEnable() => Application.onBeforeRender += UpdateTrackedHead;
    private void OnDisable()
    {
        Application.onBeforeRender -= UpdateTrackedHead;
        HideJoints(leftJoints);
        HideJoints(rightJoints);
    }

    private void OnDestroy()
    {
        if (jointMaterial != null)
            Destroy(jointMaterial);

        foreach (Transform joint in leftJoints)
            if (joint != null)
                Destroy(joint.gameObject);

        foreach (Transform joint in rightJoints)
            if (joint != null)
                Destroy(joint.gameObject);
    }

    private void LateUpdate()
    {
        UpdateTrackedHead();
        if (hands == null || !hands.running)
        {
            SubsystemManager.GetSubsystems(handSubsystems);
            hands = handSubsystems.Find(subsystem => subsystem.running);
        }

        if (hands == null)
        {
            HideJoints(leftJoints);
            HideJoints(rightJoints);
            return;
        }

        UpdateHand(hands.leftHand, MetaAimHand.left, leftController, leftJoints);
        UpdateHand(hands.rightHand, MetaAimHand.right, rightController, rightJoints);
    }

    [BeforeRenderOrder(1000)]
    private void UpdateTrackedHead()
    {
        if (!XRSettings.isDeviceActive)
            return;

        InputDevice device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (!device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || !tracked)
            return;

        if (device.TryGetFeatureValue(CommonUsages.centerEyePosition, out Vector3 position) ||
            device.TryGetFeatureValue(CommonUsages.devicePosition, out position))
            head.localPosition = position;

        if (device.TryGetFeatureValue(CommonUsages.centerEyeRotation, out Quaternion rotation) ||
            device.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation))
            head.localRotation = rotation;
    }

    private void UpdateHand(XRHand hand, MetaAimHand aim, Transform controller, Transform[] joints)
    {
        if (!hand.isTracked)
        {
            HideJoints(joints);
            return;
        }

        if (controller != null && aim != null && aim.isTracked.isPressed &&
            ((MetaAimFlags)aim.aimFlags.ReadValue() & MetaAimFlags.Valid) != 0)
        {
            controller.SetPositionAndRotation(trackingSpace.TransformPoint(aim.devicePosition.ReadValue()),
                trackingSpace.rotation * aim.deviceRotation.ReadValue());
        }

        for (int i = XRHandJointID.Wrist.ToIndex(); i < JointCount; i++)
        {
            var joint = hand.GetJoint(XRHandJointIDUtility.FromIndex(i));
            bool visible = joint.TryGetPose(out Pose pose);
            if (visible && joints[i] == null)
                joints[i] = CreateJoint(i);
            if (joints[i] == null)
                continue;
            joints[i].gameObject.SetActive(visible);
            if (visible)
                joints[i].localPosition = pose.position;
        }
    }

    private Transform CreateJoint(int index)
    {
        if (jointMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            jointMaterial = new Material(shader) { color = new Color(0.25f, 0.85f, 1f) };
        }

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = XRHandJointIDUtility.FromIndex(index).ToString();
        marker.transform.SetParent(trackingSpace, false);
        marker.transform.localScale = Vector3.one * 0.014f;
        marker.GetComponent<Collider>().enabled = false;
        Destroy(marker.GetComponent<Collider>());
        marker.GetComponent<Renderer>().sharedMaterial = jointMaterial;
        return marker.transform;
    }

    private static void HideJoints(Transform[] joints)
    {
        foreach (Transform joint in joints)
            if (joint != null && joint.gameObject.activeSelf)
                joint.gameObject.SetActive(false);
    }
}
