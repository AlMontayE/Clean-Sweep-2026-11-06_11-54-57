using UnityEngine;

public class TargetDummy : MonoBehaviour
{
    [SerializeField] private int health = 3;

    private Renderer targetRenderer;

    void Start()
    {
        targetRenderer = GetComponent<Renderer>();
    }

    public void TakeHit()
    {
        health--;

        targetRenderer.material.color = Color.red;

        Debug.Log("Target health: " + health);

        if (health <= 0)
        {
            Destroy(gameObject);
        }
    }
}
