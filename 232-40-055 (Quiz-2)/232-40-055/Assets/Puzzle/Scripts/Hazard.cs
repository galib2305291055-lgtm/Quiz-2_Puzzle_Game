using UnityEngine;

// সব রকম বিপদ (hazard): ছুঁলেই Game Over।
//   Static : লাভা পুল (নড়ে না)
//   Patrol : দুই প্রান্তের মধ্যে আসা-যাওয়া করে (গড়িয়ে চলা পাথর)
//   Orbit  : একটা কেন্দ্রের চারপাশে ঘোরে (পাথর / গদা / আগুনের গোলা)
//   Spin   : মাঝখানে খুঁটি রেখে লম্বা বার ঘোরে
public class Hazard : MonoBehaviour
{
    public enum Mode { Static, Patrol, Orbit, Spin }

    public Mode mode = Mode.Static;
    public float speed;              // Patrol: একক/সেকেন্ড, Orbit/Spin: ডিগ্রি/সেকেন্ড
    public Vector3 pointA, pointB;   // Patrol
    public float phase;              // Patrol শুরুর অবস্থান (0-1)
    public Vector3 center;           // Orbit
    public float radius;             // Orbit
    public float angle;              // Orbit / Spin
    public Transform visual;         // যে অংশটা গড়ায়/ঘোরে
    public float rollRadius;         // > 0 হলে visual গড়িয়ে চলে
    public Vector3 selfSpin;         // visual-এর নিজস্ব ঘূর্ণন (ডিগ্রি/সেকেন্ড)

    Rigidbody rb;
    float t;
    int dir = 1;

    void Awake() { rb = GetComponent<Rigidbody>(); }

    void Start()
    {
        t = phase;
        if (mode == Mode.Patrol) Teleport(Vector3.Lerp(pointA, pointB, t));
        if (mode == Mode.Orbit) Teleport(OrbitPos());
    }

    Vector3 OrbitPos()
    {
        float a = angle * Mathf.Deg2Rad;
        return center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
    }

    void Teleport(Vector3 p)
    {
        transform.position = p;
        if (rb != null) rb.position = p;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 before = rb != null ? rb.position : transform.position;
        Vector3 after = before;

        switch (mode)
        {
            case Mode.Patrol:
            {
                float len = Vector3.Distance(pointA, pointB);
                if (len < 0.01f) break;
                t += dir * speed * dt / len;
                if (t >= 1f) { t = 1f; dir = -1; }
                if (t <= 0f) { t = 0f; dir = 1; }
                after = Vector3.Lerp(pointA, pointB, t);
                MoveTo(after);
                break;
            }
            case Mode.Orbit:
                angle += speed * dt;
                after = OrbitPos();
                MoveTo(after);
                break;
            case Mode.Spin:
                angle += speed * dt;
                var rot = Quaternion.Euler(0f, angle, 0f);
                if (rb != null) rb.MoveRotation(rot); else transform.rotation = rot;
                break;
        }

        if (visual == null) return;
        Vector3 delta = after - before;
        delta.y = 0f;
        if (rollRadius > 0f && delta.sqrMagnitude > 1e-8f)
        {
            Vector3 axis = Vector3.Cross(Vector3.up, delta.normalized);
            visual.Rotate(axis, delta.magnitude / rollRadius * Mathf.Rad2Deg, Space.World);
        }
        if (selfSpin != Vector3.zero) visual.Rotate(selfSpin * dt, Space.Self);
    }

    void MoveTo(Vector3 p)
    {
        if (rb != null) rb.MovePosition(p); else transform.position = p;
    }
}
