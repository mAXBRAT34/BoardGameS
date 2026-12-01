using System.Collections;
using UnityEngine;

public class DiceController : MonoBehaviour
{
    public float jumpForce = 5f;
    public float rotationForce = 10f;

    private Rigidbody rb;
    private bool isRolling = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void OnMouseDown()
    {
        if (!isRolling)
        {
            StartCoroutine(RollDice());
        }
    }

    IEnumerator RollDice()
    {
        isRolling = true;

        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        rb.AddTorque(
            Random.onUnitSphere * rotationForce,
            ForceMode.Impulse
        );

        yield return new WaitForSeconds(1f);

        yield return new WaitUntil(() => rb.IsSleeping());

        isRolling = false;
    }
}