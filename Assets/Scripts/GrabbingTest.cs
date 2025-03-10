using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using UnityEngine;

public class GrabbingTest : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    // GrabInteractable _grab;
    InteractableState _state = default;
    HandGrabInteractable _hand;
    void Start()
    {
        //_grab = GetComponent<GrabInteractable>();
        _hand = GetComponent<HandGrabInteractable>();

        _state = _hand.State;
        Debug.Log($"GO:{name} grab state _________________ {_state}");
    }

    // Update is called once per frame
    void Update()
    {
       var st = _hand.State;
       if (st != _state) {
        _state = st;
        Debug.Log($"GO:{name} grab state _________________ {_state}");
       }
    }
}
