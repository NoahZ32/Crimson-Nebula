using UnityEngine;

/// <summary>
/// DEBUG SCRIPT - Attach to your planet to test if triggers are working
/// </summary>
public class DebugPlanetTrigger : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        GameObject rootObject = other.transform.root.gameObject;
        
        Debug.Log($"[DEBUG] Trigger entered!");
        Debug.Log($"[DEBUG] - Colliding object: {other.gameObject.name} (Tag: {other.tag})");
        Debug.Log($"[DEBUG] - Root object: {rootObject.name} (Tag: {rootObject.tag})");
        
        if (rootObject.CompareTag("Player"))
        {
            Debug.Log("[DEBUG] ✅ ROOT is tagged as Player! Transition should work!");
        }
        else
        {
            Debug.LogWarning($"[DEBUG] ❌ ROOT is NOT tagged as Player! Current tag: {rootObject.tag}");
            Debug.LogWarning("[DEBUG] Make sure the ROOT GameObject (parent) is tagged as 'Player'");
        }
    }
}
