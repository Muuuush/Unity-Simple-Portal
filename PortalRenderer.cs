using UnityEngine;

public class PortalRenderer : MonoBehaviour
{
    [Range(0, 10)]
    public int recurseNumber = 1;
    public Transform targetT;
    public Transform screenT;
    public Camera assistantCam;
    public Renderer playerRenderer;

    private RenderTexture presentTex;
    private Transform mainCameraT;
    private Material screenMaterial;

    void Start()
    {
        mainCameraT = Camera.main.transform;
        screenMaterial = screenT.GetComponent<Renderer>().material;
        SetCamAndTex();
    }

    private void SetCamAndTex()
    {
        presentTex = RenderTexture.GetTemporary(Camera.main.pixelWidth, Camera.main.pixelHeight, 32);
        screenMaterial.SetTexture("BaseTexture", presentTex);

        assistantCam.forceIntoRenderTexture  = true;
        assistantCam.aspect = Camera.main.aspect;
        assistantCam.fieldOfView = Camera.main.fieldOfView;
    }

    void LateUpdate()
    {
        ProtectFromClipping();

        // Rendering
        RenderTexture rt = RenderTexture.active;
        RenderTexture.active = presentTex;
        GL.Clear(true, true, Color.clear);
        RenderTexture.active = rt;
        screenMaterial.SetTexture("BaseTexture", presentTex);
        var toBePresent = RenderPortal(mainCameraT);
        if (toBePresent != null)
        {
            RenderTexture.ReleaseTemporary(presentTex);
            presentTex = toBePresent;
            screenMaterial.SetTexture("BaseTexture", presentTex);
        }
    }
    RenderTexture RenderPortal(Transform camT, int recurseCount = 0)
    {
        if (!InTheView(camT))
            return null;
        Matrix4x4 assistantCamPR = targetT.localToWorldMatrix * transform.worldToLocalMatrix * camT.localToWorldMatrix;
        assistantCam.transform.SetPositionAndRotation(assistantCamPR.GetColumn(3), assistantCamPR.rotation);
        if (recurseCount < recurseNumber)
        {
            var prevRender = RenderPortal(assistantCam.transform, recurseCount + 1);
            if (prevRender != null)
            {
                RenderTexture.ReleaseTemporary(presentTex);
                presentTex = prevRender;
                screenMaterial.SetTexture("BaseTexture", presentTex);
            }
        }
        assistantCam.transform.SetPositionAndRotation(assistantCamPR.GetColumn(3), assistantCamPR.rotation);
        SetObliqueProjectionMatrix(assistantCam, targetT);
        RenderTexture renderTexture = RenderTexture.GetTemporary(Camera.main.pixelWidth, Camera.main.pixelHeight, 32);
        assistantCam.targetTexture = renderTexture;
        assistantCam.Render();
        return renderTexture;
    }
    void SetObliqueProjectionMatrix(Camera camera, Transform targetPortal)
    {
        float signedDis = Vector3.Dot(targetPortal.forward, targetPortal.position - camera.transform.position);
        if (Mathf.Abs(signedDis) < 0.5f)
        {
            camera.ResetProjectionMatrix();
            return;
        }
        var dir = System.Math.Sign(signedDis);

        Vector3 camSpacePos = camera.worldToCameraMatrix.MultiplyPoint(targetPortal.position);
        Vector4 camSpaceNormal = camera.worldToCameraMatrix.MultiplyVector(targetPortal.forward) * dir;
        float camSpaceDistance = -Vector3.Dot(camSpacePos, camSpaceNormal);
        camera.projectionMatrix = camera.CalculateObliqueMatrix(
            new Vector4(camSpaceNormal.x, camSpaceNormal.y, camSpaceNormal.z, camSpaceDistance)
        );
    }
    private void ProtectFromClipping()
    {
        Camera main = Camera.main;
        screenT.localScale = new Vector3(1, 1, 1e-20f);
        screenT.localPosition = Vector3.zero;
        if (Mathf.Abs(transform.InverseTransformPoint(mainCameraT.transform.position).x) <= 0.5f ||
            Mathf.Abs(transform.InverseTransformPoint(mainCameraT.transform.position).y) <= 0.5f)
        {
            float halfHeight = Mathf.Tan(0.5f * main.fieldOfView * Mathf.Deg2Rad) * main.nearClipPlane;
            float halfWidth = halfHeight * main.aspect;
            float disToNearCorner = new Vector3(halfWidth, halfHeight, main.nearClipPlane).magnitude;
            float PortalPlaneDst = Vector3.Dot(mainCameraT.position - transform.position, transform.forward);

            if (Mathf.Abs(PortalPlaneDst) <= disToNearCorner)
            {
                screenT.localScale = new Vector3(screenT.localScale.x, screenT.localScale.y, disToNearCorner);
                screenT.localPosition = (PortalPlaneDst > 0 ? -0.5f : 0.5f) * disToNearCorner * Vector3.forward;
            }
        }
    }
    private bool InTheView(Transform camT)
    {
        Vector3[] corners = new Vector3[4] {
            new Vector3( 0.5f,  0.5f, 0),
            new Vector3( 0.5f, -0.5f, 0),
            new Vector3(-0.5f,  0.5f, 0),
            new Vector3(-0.5f, -0.5f, 0)
        };
        foreach (var cor in corners)
        {
            var worldPos = transform.TransformPoint(cor);
            if (camT.InverseTransformPoint(worldPos).z >= 0) 
                return true;
        }
        return false;
    }
}
