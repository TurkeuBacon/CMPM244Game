using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CatText : MonoBehaviour {

    [SerializeField]
    private float interractionRange;

    [SerializeField]
    private Text[] textBoxes;
    [SerializeField]
    private int textMaxLength;
    [SerializeField]
    private Color optionColor = new Color(0.15f, 0.35f, 0.9f);
    [SerializeField]
    private CatInventory inventory;

    private NPCDialogue lastTarget;
    private TextBoxData[] steps;
    private int stepIndex;
    private Transform panel;
    private Color[] baseColors;
    private GrammarTest music;

    void Start() {
        if(inventory == null) inventory = GetComponent<CatInventory>();
        if(inventory == null) Debug.LogWarning("CatText: no CatInventory found, GIVE lines will do nothing.");
        music = FindFirstObjectByType<GrammarTest>();
        if(music == null) Debug.LogWarning("CatText: no GrammarTest music generator in the scene, MUSIC lines will be ignored.");
        panel = textBoxes[0].transform.parent;
        baseColors = new Color[textBoxes.Length];
        for(int i = 0; i < textBoxes.Length; i++) {
            baseColors[i] = textBoxes[i].color;
        }
        EndDialogue();
    }

    void Update() {
        NPCDialogue[] npcs = FindObjectsByType<NPCDialogue>(FindObjectsSortMode.None);
        NPCDialogue closest = null;
        float closestSqrDist = float.MaxValue;
        foreach(NPCDialogue npc in npcs) {
            float currSqrDist = (transform.position - npc.transform.position).sqrMagnitude;
            if(currSqrDist > Mathf.Pow(interractionRange, 2)) {
                continue;
            }
            if(currSqrDist < closestSqrDist) {
                closest = npc;
                closestSqrDist = currSqrDist;
            }
        }
        if(closest == null) {
            if(lastTarget != null) {
                lastTarget.removeTarget();
                EndDialogue();
            }
        } else if(!closest.Equals(lastTarget)) {
            closest.SetTarget();
        }
        lastTarget = closest;

        if (Keyboard.current.eKey.wasPressedThisFrame) {
            if(steps == null && closest != null) {
                StartDialogue(closest);
            } else {
                AdvanceStep();
            }
        }
        if(steps != null && steps[stepIndex].option) {
            if(Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame) SelectOption(0);
            if(Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame) SelectOption(1);
        }
    }

    private void StartDialogue(NPCDialogue npc) {
        steps = npc.GetDialogue(textMaxLength);
        if(steps.Length == 0) {
            Debug.LogWarning($"Dialogue for '{npc.name}' is empty.");
            steps = null;
            return;
        }
        panel.gameObject.SetActive(true);
        stepIndex = 0;
        ApplyMusic(steps[0]);
        ShowCurrent();
    }

    private void AdvanceStep() {
        if(steps == null || steps[stepIndex].option) return;
        stepIndex++;
        ShowCurrent();
    }

    private void SelectOption(int optionIndex) {
        TextBoxData step = steps[stepIndex];
        if(step.requestItem != null && optionIndex == 0 && inventory != null) {
            inventory.removeItem(step.requestItem);
        }
        string target = step.nextFiles[optionIndex];
        if(target == null) {
            Debug.LogWarning($"Option '{step.lines[optionIndex + 1]}' has no dialogue to jump to.");
            EndDialogue();
            return;
        }
        steps = lastTarget.GetDialogueByName(target, textMaxLength);
        if(steps.Length == 0) {
            Debug.LogWarning($"Dialogue file '{target}' is empty.");
            EndDialogue();
            return;
        }
        stepIndex = 0;
        ApplyMusic(steps[0]);
        ShowCurrent();
    }

    private void ApplyMusic(TextBoxData step) {
        if(step.hasMusic && music != null) {
            music.SetMood(step.musicValence, step.musicArousal);
        }
    }

    private void ShowCurrent() {
        while(stepIndex < steps.Length && steps[stepIndex].requestItem != null && !HasItem(steps[stepIndex].requestItem)) {
            stepIndex++;
        }
        if(stepIndex >= steps.Length) {
            EndDialogue();
            return;
        }
        ShowStep();
    }

    private bool HasItem(string item) {
        return inventory != null && inventory.hasItem(item);
    }

    private void ShowStep() {
        TextBoxData step = steps[stepIndex];
        for(int i = 0; i < textBoxes.Length; i++) {
            Text box = textBoxes[i];
            if(i < step.lines.Length) {
                box.gameObject.SetActive(true);
                bool isChoice = step.option && i > 0;
                box.text = isChoice ? $"{i}. {step.lines[i]}" : step.lines[i];
                box.color = isChoice ? optionColor : baseColors[i];
            } else {
                box.gameObject.SetActive(false);
            }
        }
        if(step.giveItems != null && inventory != null) {
            foreach(string item in step.giveItems) {
                inventory.addItem(item);
            }
        }
    }

    private void EndDialogue() {
        panel.gameObject.SetActive(false);
        steps = null;
    }
}
