using System.Collections;
using UnityEngine;

// প্লেয়ার কিউব: মসৃণভাবে ত্বরণ নিয়ে চলে, চলার দিকে একটু হেলে যায়।
// Hazard ছুঁলে টুকরো টুকরো হয়ে ভেঙে যায়, Beacon-এ পৌঁছালে আলোর মধ্যে উঠে যায়।
[RequireComponent(typeof(Rigidbody))]
public class PlayerCube : MonoBehaviour
{
    public float speed = 6f;
    public float acceleration = 38f;
    public Transform body;
    public Material material;

    Rigidbody rb;
    Vector3 velocity;
    bool done;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    void FixedUpdate()
    {
        if (done) return;
        var gm = GameManager.Instance;
        Vector3 target = Vector3.zero;
        if (gm != null && gm.state == GameManager.State.Playing)
        {
            Vector2 m = InputKeys.Move();
            target = new Vector3(m.x, 0f, m.y) * speed;
        }
        velocity = Vector3.MoveTowards(velocity, target, acceleration * Time.fixedDeltaTime);
        SetVelocity(velocity);
    }

    void Update()
    {
        if (body == null || done) return;
        // চলার দিকে হালকা হেলে পড়া + সামান্য ওঠানামা = জীবন্ত অনুভূতি
        Vector3 v = velocity / Mathf.Max(speed, 0.01f);
        Quaternion lean = Quaternion.Euler(v.z * 9f, 0f, -v.x * 9f);
        body.localRotation = Quaternion.Slerp(body.localRotation, lean, Time.deltaTime * 10f);
        float bob = Mathf.Sin(Time.time * 6f) * 0.02f * Mathf.Clamp01(v.magnitude);
        body.localPosition = new Vector3(0f, bob, 0f);
    }

    void SetVelocity(Vector3 v)
    {
        if (rb.isKinematic) return;
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    void OnCollisionEnter(Collision c)
    {
        if (c.collider.GetComponentInParent<Hazard>() != null && GameManager.Instance != null)
            GameManager.Instance.Lose();
    }

    void OnTriggerEnter(Collider other)
    {
        if (GameManager.Instance == null) return;
        if (other.GetComponentInParent<Hazard>() != null) GameManager.Instance.Lose();
        else if (other.GetComponentInParent<GoalZone>() != null) GameManager.Instance.Win();
    }

    // ---------- Lose: কিউব ভেঙে টুকরো ছড়িয়ে পড়ে ----------
    public void Shatter()
    {
        if (done) return;
        SetVelocity(Vector3.zero);
        done = true;
        rb.isKinematic = true;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        if (body != null) body.gameObject.SetActive(false);
        var lt = GetComponentInChildren<Light>();
        if (lt != null) lt.enabled = false;

        const int n = 3;
        float piece = 0.8f / n;
        for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
                for (int z = 0; z < n; z++)
                {
                    var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    p.name = "Shard";
                    p.transform.SetParent(transform.parent, true);
                    Vector3 local = new Vector3(x - 1, y - 1, z - 1) * piece;
                    p.transform.position = transform.position + local;
                    p.transform.localScale = Vector3.one * piece * 0.92f;
                    if (material != null) p.GetComponent<Renderer>().sharedMaterial = material;
                    var prb = p.AddComponent<Rigidbody>();
                    prb.mass = 0.1f;
                    Vector3 dir = (local.normalized + Vector3.up * 1.2f + Random.insideUnitSphere * 0.4f).normalized;
                    prb.AddForce(dir * Random.Range(3.5f, 6f), ForceMode.VelocityChange);
                    prb.AddTorque(Random.insideUnitSphere * 12f, ForceMode.VelocityChange);
                }
    }

    // ---------- Win: Beacon-এর আলোয় ভেসে ওঠে ----------
    public void Ascend(Vector3 goal)
    {
        if (done) return;
        SetVelocity(Vector3.zero);
        done = true;
        rb.isKinematic = true;
        StartCoroutine(AscendRoutine(goal));
    }

    IEnumerator AscendRoutine(Vector3 goal)
    {
        Vector3 start = transform.position;
        Vector3 top = new Vector3(goal.x, start.y + 2.4f, goal.z);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 1.1f;
            float e = t * t * (3f - 2f * t);
            transform.position = Vector3.Lerp(start, top, e);
            if (body != null)
            {
                body.Rotate(0f, 540f * Time.deltaTime, 0f, Space.World);
                body.localScale = Vector3.one * Mathf.Lerp(0.8f, 0.25f, e);
            }
            yield return null;
        }
    }
}
