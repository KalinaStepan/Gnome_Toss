using UnityEngine;

// Final art can implement this contract and replace the placeholder in the Inspector.
public abstract class FortressBattleView : MonoBehaviour
{
    public abstract void Bind(FortressBattle battle);
    public abstract void Clear();
}
