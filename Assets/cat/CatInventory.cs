using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CatInventory : MonoBehaviour
{
    private List<(string, int)> inventory;
    [SerializeField]
    private Text inventory_text_box;

    void Start() {
        inventory = new List<(string, int)>();
    }

    public bool hasItem(string item) {
        string lower = item.ToLower();
        foreach((string, int) currItem in inventory) {
            if(currItem.Item1.Equals(lower)) {
                return true;
            }
        }
        return false;
    }

    public void setDisplay() {
        if(inventory_text_box == null) return;
        string displayText = "";

        foreach((string, int) item in inventory) {
            displayText += item.Item1 + " x" + item.Item2 + "\n";
        }

        inventory_text_box.text = displayText;
    }
    
    public void addItem(string item) {
        item = item.ToLower();
        for(int i = 0; i < inventory.Count; i++) {
            if(inventory[i].Item1.Equals(item)) {
                inventory[i] = (inventory[i].Item1, inventory[i].Item2 + 1);
                setDisplay();
                return;
            }
        }
        inventory.Add((item, 1));
        setDisplay();
    }

    public void removeItem(string item) {
        item = item.ToLower();
        for(int i = 0; i < inventory.Count; i++) {
            if(inventory[i].Item1.Equals(item)) {
                inventory[i] = (inventory[i].Item1, inventory[i].Item2 - 1);
                if(inventory[i].Item2 == 0) {
                    inventory.RemoveAt(i);
                }
                setDisplay();
                return;
            }
        }
        Debug.Log("Uh Oh");
    }
}
