using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public Transform opponent;
    public float distance = 4.5f;
    public float height = 2.4f;
    public float smoothSpeed = 10f;
    public float wallOffset = 0.35f; // jarak aman dari dinding

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 pivot = target.position + Vector3.up * 1.5f;

        Vector3 backDir = -target.forward;
        if (opponent != null)
        {
            Vector3 toTarget = target.position - opponent.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.1f)
                backDir = toTarget.normalized;
        }

        Vector3 desiredPos = target.position + backDir * distance + Vector3.up * height;

        // Cek tabrakan kamera dengan dinding Colosseum (abaikan badan kedua pemain)
        Vector3 rayDir = desiredPos - pivot;
        float maxDist = rayDir.magnitude;
        RaycastHit[] hits = Physics.SphereCastAll(pivot, 0.25f, rayDir.normalized, maxDist);

        float closestDist = maxDist;
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.IsChildOf(target) || (opponent != null && hit.transform.IsChildOf(opponent)))
                continue;

            if (hit.distance < closestDist)
                closestDist = hit.distance;
        }

        // Kalau terhalang dinding, majukan kamera ke dalam arena & naikkan sedikit
        Vector3 finalPos = pivot + rayDir.normalized * Mathf.Max(0.8f, closestDist - wallOffset);
        if (closestDist < maxDist)
        {
            finalPos.y += (maxDist - closestDist) * 0.25f;
        }

        transform.position = Vector3.Lerp(transform.position, finalPos, smoothSpeed * Time.deltaTime);

        Vector3 lookPoint = target.position + Vector3.up * 1.3f;
        if (opponent != null)
        {
            lookPoint = Vector3.Lerp(target.position, opponent.position, 0.35f) + Vector3.up * 1.2f;
        }
        transform.LookAt(lookPoint);
    }
}