using UnityEngine;

/// <summary>A finished suit waits here. WEAR puts it on you, and pressing it again takes it off.</summary>
public class SuitStand : MonoBehaviour
{
    public Weapon suit; public Sign sign;
    public void Put(Weapon w) { if (suit) { if (PlayerBody.I.suit == suit) PlayerBody.I.TakeOff(); Destroy(suit.gameObject); } suit = w; Home(); sign.Text = w.def.title + "\nPRESS TO WEAR"; }
    public void Home() { suit.transform.SetParent(null, true); suit.transform.SetPositionAndRotation(transform.position, transform.rotation); }
    public void Wear() { if (!suit) { sign.Text = "BUILD A SUIT\nFIRST"; return; } if (PlayerBody.I.suit == suit) { PlayerBody.I.TakeOff(); sign.Text = suit.def.title + "\nPRESS TO WEAR"; } else { PlayerBody.I.Wear(suit); Shop.I.Tidy(); sign.Text = "SUIT ON\nPRESS TO TAKE OFF"; } }
}
