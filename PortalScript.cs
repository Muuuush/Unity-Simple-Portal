using System.Collections.Generic;
using UnityEngine;

public class PortalScript : MonoBehaviour
{
    public Collider region;
    public Transform screenT;
    public PortalScript correspondPortal;

    struct TravelerInfo
    {
        public PortalTraveler traveler;
        public Vector3 prevPosition;
        public GameObject copy;

        public TravelerInfo(PortalTraveler traveler)
        {
            this.traveler = traveler;
            this.prevPosition = traveler.transform.position;
            this.copy = null;
        }
        public void DestroyCopy()
        {
            Destroy(this.copy);
        }
    }
    private List<TravelerInfo> travelerInfos;
    static Vector3 GetTravelVelocity(Vector3 vel, Transform currentPortal, Transform targetPortal)
    {
        var originRelativeVel = currentPortal.InverseTransformDirection(vel);
        var relativeVel = new Vector3(originRelativeVel.x, originRelativeVel.y, originRelativeVel.z);
        return targetPortal.TransformDirection(relativeVel);
    }


    private void Start()
    {
        travelerInfos = new List<TravelerInfo>();
    }
    public void Update()
    {
        for (int i = 0; i < travelerInfos.Count; i++)
        {
            TravelerInfo info = travelerInfos[i];

            var currDir = info.traveler.transform.position - transform.position;
            var prevDir = info.prevPosition - transform.position;
            if (System.Math.Sign(Vector3.Dot(currDir, transform.forward)) != System.Math.Sign(Vector3.Dot(prevDir, transform.forward)))
            {
                Teleport(info.traveler.gameObject, transform, correspondPortal.transform);
                Collider collider = info.traveler.GetComponent<Collider>();
                if (collider)
                {
                    RemoveTraveler(info.traveler);
                    correspondPortal.OnTriggerEnter(collider);
                    i--;
                }
            }

            info.prevPosition = info.traveler.transform.position;
        }
    }
    public void LateUpdate()
    {
        foreach (var info in travelerInfos)
        {
            if (!info.copy) continue;

            SetCopyTransform(info.traveler.gameObject, info.copy, transform, correspondPortal.transform);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        PortalTraveler traveler = other.GetComponent<PortalTraveler>();
        if (traveler == null || travelerInfos.Exists(t => (t.traveler == traveler))) return;
        AddTraveler(traveler);
    }

    private void OnTriggerExit(Collider other)
    {
        PortalTraveler traveler = other.GetComponent<PortalTraveler>();
        if (traveler == null) return;
        RemoveTraveler(traveler);
    }
    private void AddTraveler(PortalTraveler traveler)
    {
        var newInfo = new TravelerInfo(traveler);
        if (!traveler.player)
        {
            newInfo.copy = DuplicateForPortal(traveler.gameObject);
        }
        travelerInfos.Add(newInfo);
    }
    private void RemoveTraveler(PortalTraveler traveler)
    {
        var info = travelerInfos.Find(t => (t.traveler == traveler));
        if (info.traveler != null)
        {
            MeshRenderer meshRenderer = info.traveler.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                meshRenderer.material.SetVector("CustomClipPlane", Vector4.zero);
            }
            travelerInfos.Remove(info);
            info.DestroyCopy();
        }
    }

    private void Teleport(GameObject gb, Transform from, Transform to)
    {
        Matrix4x4 m = to.localToWorldMatrix * from.worldToLocalMatrix * gb.transform.localToWorldMatrix;
        gb.transform.SetPositionAndRotation(m.GetPosition(), m.rotation);
        Rigidbody rb = gb.GetComponent<Rigidbody>();
        if (rb != null)
            rb.linearVelocity = GetTravelVelocity(rb.linearVelocity, from, to);
    }
    private void SetCopyTransform(GameObject gb, GameObject copy, Transform from, Transform to)
    {
        Matrix4x4 m = to.localToWorldMatrix * from.worldToLocalMatrix * gb.transform.localToWorldMatrix;
        copy.transform.SetPositionAndRotation(m.GetPosition(), m.rotation);
    }
    public GameObject DuplicateForPortal(GameObject originalObject)
    {
        GameObject renderCopy = new GameObject(originalObject.name + "_PortalRenderCopy");
        SetCopyTransform(originalObject, renderCopy, transform, correspondPortal.transform);

        MeshFilter originalMeshFilter = originalObject.GetComponent<MeshFilter>();
        if (originalMeshFilter != null)
        {
            MeshFilter newMeshFilter = renderCopy.AddComponent<MeshFilter>();
            newMeshFilter.mesh = originalMeshFilter.mesh;

            MeshRenderer originalRenderer = originalObject.GetComponent<MeshRenderer>();
            if (originalRenderer != null)
            {
                MeshRenderer newRenderer = renderCopy.AddComponent<MeshRenderer>();
                newRenderer.materials = originalRenderer.materials;

                Vector3 objClipPlaneN = PortalSideNormal(transform, originalObject.transform.position);
                float objClipPlaneD = Vector3.Dot(transform.position, objClipPlaneN);
                originalRenderer.material.SetVector("CustomClipPlane", new Vector4(objClipPlaneN.x, objClipPlaneN.y, objClipPlaneN.z, objClipPlaneD));

                Vector3 copyClipPlaneN = -PortalSideNormal(correspondPortal.transform, renderCopy.transform.position);
                float copyClipPlaneD = Vector3.Dot(correspondPortal.transform.position, copyClipPlaneN);
                newRenderer.material.SetVector("CustomClipPlane", new Vector4(copyClipPlaneN.x, copyClipPlaneN.y, copyClipPlaneN.z, copyClipPlaneD));
            }
        }

        return renderCopy;
    }
    static Vector3 PortalSideNormal(Transform portalT, Vector3 p)
    {
        if (Vector3.Dot(portalT.forward, p - portalT.position) > 0)
            return portalT.forward;
        else
            return -portalT.forward;
    }
}
