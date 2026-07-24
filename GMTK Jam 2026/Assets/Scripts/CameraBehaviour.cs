using UnityEngine;

public class CameraBehaviour : MonoBehaviour
{
    public Camera mainCam; 
    public Transform cameraPivot;
    public Transform referencePoint;
    private Quaternion startRot; 
    private void Start()
    {
        startRot = cameraPivot.rotation; 
    }
    private void Update()
    {
        Ray mouseRay = mainCam.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, 0);
        groundPlane.Raycast(mouseRay, out float distance);
        Vector3 intersectPoint = mouseRay.origin + mouseRay.direction * distance;
        Vector3 delta = referencePoint.position - intersectPoint;
        delta = Vector3.Reflect(delta, Vector3.up);

        Quaternion max = Quaternion.LookRotation(-delta, -Vector3.forward);
        Quaternion goal = Quaternion.Slerp(startRot, max, 0.5f);
        cameraPivot.rotation = goal; 
    }
}
