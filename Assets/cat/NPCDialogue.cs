using System;
using System.Collections.Generic;
using UnityEngine;

public class NPCDialogue : MonoBehaviour
{
    private const string DIALOGUE_FOLDER = "Dialogue";
    private const string NAME_PREFIX = "NAME:";
    private const string OPTION_KEYWORD = "OPTION";
    private const string GIVE_KEYWORD = "GIVE";
    private const string REQUEST_KEYWORD = "REQUEST";
    private const string MUSIC_KEYWORD = "MUSIC";
    private const int LINES_PER_STEP = 3;

    [SerializeField]
    private TextAsset textFile;
    
    [SerializeField]
    private Color talkColor;

    private string startDialogueName;

    private static Dictionary<string, TextAsset> dialogueLibrary;
    private static Dictionary<string, TextBoxData[]> parseCache;

    private SpriteRenderer spriteRenderer;
    private static NPCDialogue currPlayerTarget = null;

    private void Start() {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if(spriteRenderer == null) Debug.LogWarning($"NPC '{name}' has no SpriteRenderer, it can't be highlighted as a target.");
        LoadDialogueLibrary();
    }

    public void SetTarget() {
        if(currPlayerTarget != null && !currPlayerTarget.Equals(this)) {
            currPlayerTarget.removeTarget();
        }
        currPlayerTarget = this;

        if(spriteRenderer != null) spriteRenderer.color = talkColor;
    }
    public void removeTarget() {
        if(spriteRenderer != null) spriteRenderer.color = Color.white;
        currPlayerTarget = null;
    }

    public void SetDialogueFile(string dialogueName) {
        startDialogueName = dialogueName;
    }

    public TextBoxData[] GetDialogue(int maxLineLen) {
        LoadDialogueLibrary();
        if(startDialogueName != null) {
            if(!dialogueLibrary.TryGetValue(startDialogueName, out TextAsset namedAsset)) {
                Debug.LogWarning($"NPC '{name}': no dialogue file with NAME '{startDialogueName}'.");
                return Array.Empty<TextBoxData>();
            }
            return GetParsed(namedAsset, maxLineLen);
        }
        if(textFile == null) {
            Debug.LogWarning($"NPC '{name}' has no dialogue text file assigned.");
            return Array.Empty<TextBoxData>();
        }
        return GetParsed(textFile, maxLineLen);
    }

    public TextBoxData[] GetDialogueByName(string dialogueName, int maxLineLen) {
        LoadDialogueLibrary();
        if(dialogueName == null || !dialogueLibrary.TryGetValue(dialogueName, out TextAsset asset)) {
            Debug.LogWarning($"No dialogue file with NAME '{dialogueName}' in Resources/{DIALOGUE_FOLDER}.");
            return Array.Empty<TextBoxData>();
        }
        return GetParsed(asset, maxLineLen);
    }

    private static void LoadDialogueLibrary() {
        if(dialogueLibrary != null) return;
        dialogueLibrary = new Dictionary<string, TextAsset>();
        parseCache = new Dictionary<string, TextBoxData[]>();
        foreach(TextAsset asset in Resources.LoadAll<TextAsset>(DIALOGUE_FOLDER)) {
            string dialogueName = ParseNameHeader(asset.text) ?? asset.name;
            if(dialogueLibrary.ContainsKey(dialogueName)) {
                Debug.LogWarning($"Duplicate dialogue NAME '{dialogueName}' (from '{asset.name}'), keeping the first one.");
                continue;
            }
            dialogueLibrary.Add(dialogueName, asset);
        }
    }

    private static TextBoxData[] GetParsed(TextAsset asset, int maxLineLen) {
        if(parseCache.TryGetValue(asset.name, out TextBoxData[] parsed)) return parsed;
        parsed = ParseDialogue(asset, maxLineLen);
        parseCache.Add(asset.name, parsed);
        return parsed;
    }

    private static string ParseNameHeader(string text) {
        foreach(string rawLine in text.Split('\n')) {
            string line = rawLine.Trim();
            if(line.Length == 0) continue;
            if(line.StartsWith(NAME_PREFIX, StringComparison.OrdinalIgnoreCase)) {
                string headerName = line.Substring(NAME_PREFIX.Length).Trim();
                return headerName.Length > 0 ? headerName : null;
            }
            break;
        }
        return null;
    }

    private static TextBoxData[] ParseDialogue(TextAsset asset, int maxLineLen) {
        List<TextBoxData> steps = new List<TextBoxData>();
        List<string> stepBuffer = new List<string>();
        List<string> pendingGives = new List<string>();
        bool hasMusic = false;
        float musicValence = 0f, musicArousal = 0f;
        string[] rawLines = asset.text.Split('\n');
        int i = 0;

        while(i < rawLines.Length) {
            string line = rawLines[i++].Trim();
            if(line.Length == 0 || line.StartsWith(NAME_PREFIX, StringComparison.OrdinalIgnoreCase)) continue;
            if(line.StartsWith(MUSIC_KEYWORD) && line.Contains(">")) {
                if(TryParseMood(asset, line, out float valence, out float arousal)) {
                    hasMusic = true;
                    musicValence = valence;
                    musicArousal = arousal;
                }
                continue;
            }
            if(line.Equals(OPTION_KEYWORD)) {
                AddPlainStep(stepBuffer, pendingGives, steps);
                TextBoxData optionStep = ParseOptionStep(asset, rawLines, ref i);
                if(optionStep.lines != null) steps.Add(optionStep);
                break;
            }
            if(line.StartsWith(GIVE_KEYWORD) && line.Contains(">")) {
                string item = ParseItemName(asset, line);
                if(item != null) pendingGives.Add(item);
                continue;
            }
            if(line.StartsWith(REQUEST_KEYWORD) && line.Contains(">")) {
                AddPlainStep(stepBuffer, pendingGives, steps);
                TextBoxData requestStep = ParseRequestStep(asset, line, rawLines, ref i);
                if(requestStep.lines != null) steps.Add(requestStep);
                break;
            }
            stepBuffer.AddRange(ChopLine(line, maxLineLen));
            while(stepBuffer.Count >= LINES_PER_STEP) {
                AddPlainStep(stepBuffer.GetRange(0, LINES_PER_STEP), pendingGives, steps);
                stepBuffer.RemoveRange(0, LINES_PER_STEP);
            }
        }
        AddPlainStep(stepBuffer, pendingGives, steps);
        if(pendingGives.Count > 0 && steps.Count > 0) {
            TextBoxData last = steps[steps.Count - 1];
            string[] merged = new string[last.giveItems.Length + pendingGives.Count];
            last.giveItems.CopyTo(merged, 0);
            pendingGives.CopyTo(merged, last.giveItems.Length);
            last.giveItems = merged;
            steps[steps.Count - 1] = last;
        }
        if(hasMusic && steps.Count > 0) {
            TextBoxData first = steps[0];
            first.hasMusic = true;
            first.musicValence = musicValence;
            first.musicArousal = musicArousal;
            steps[0] = first;
        }
        return steps.ToArray();
    }

    private static bool TryParseMood(TextAsset asset, string line, out float valence, out float arousal) {
        valence = 0f;
        arousal = 0f;
        int split = line.IndexOf('>');
        string[] parts = line.Substring(split + 1).Split(',');
        if(parts.Length != 2 || !float.TryParse(parts[0].Trim(), out valence) || !float.TryParse(parts[1].Trim(), out arousal)) {
            Debug.LogWarning($"Dialogue file '{asset.name}': MUSIC line '{line}' needs two numbers: 'MUSIC > valence, arousal'.");
            return false;
        }
        return true;
    }

    private static TextBoxData ParseOptionStep(TextAsset asset, string[] rawLines, ref int i) {
        string question = ReadNonEmptyLine(rawLines, ref i);
        string option1 = ReadNonEmptyLine(rawLines, ref i);
        string option2 = ReadNonEmptyLine(rawLines, ref i);
        if(option1 == null || option2 == null) {
            Debug.LogWarning($"Dialogue file '{asset.name}': an OPTION block needs a question line and 2 option lines.");
            return new TextBoxData();
        }
        return new TextBoxData {
            option = true,
            lines = new string[] { question ?? "", SplitOptionDisplay(option1), SplitOptionDisplay(option2) },
            nextFiles = new string[] { SplitOptionTarget(asset, option1), SplitOptionTarget(asset, option2) },
        };
    }

    private static TextBoxData ParseRequestStep(TextAsset asset, string line, string[] rawLines, ref int i) {
        string item = ParseItemName(asset, line);
        string denyTarget = ReadNonEmptyLine(rawLines, ref i);
        string acceptTarget = ReadNonEmptyLine(rawLines, ref i);
        if(item == null || denyTarget == null || acceptTarget == null) {
            Debug.LogWarning($"Dialogue file '{asset.name}': a REQUEST block needs an item and 2 target lines (deny, then accept).");
            return new TextBoxData();
        }
        return new TextBoxData {
            option = true,
            requestItem = item,
            lines = new string[] { $"Give \"{item}\"?", "Give", "Not give" },
            nextFiles = new string[] { acceptTarget, denyTarget },
        };
    }

    private static string ReadNonEmptyLine(string[] rawLines, ref int i) {
        while(i < rawLines.Length) {
            string line = rawLines[i++].Trim();
            if(line.Length > 0) return line;
        }
        return null;
    }

    private static string SplitOptionDisplay(string line) {
        int split = line.IndexOf('>');
        return (split < 0 ? line : line.Substring(0, split)).Trim();
    }

    private static string SplitOptionTarget(TextAsset asset, string line) {
        int split = line.IndexOf('>');
        if(split < 0) {
            Debug.LogWarning($"Dialogue file '{asset.name}': option '{line}' is missing a '> target' part.");
            return null;
        }
        string target = line.Substring(split + 1).Trim();
        return target.Length > 0 ? target : null;
    }

    private static string ParseItemName(TextAsset asset, string line) {
        int split = line.IndexOf('>');
        string item = line.Substring(split + 1).Trim();
        if(item.Length >= 2 && item[0] == '"' && item[item.Length - 1] == '"') {
            item = item.Substring(1, item.Length - 2).Trim();
        }
        if(item.Length == 0) {
            Debug.LogWarning($"Dialogue file '{asset.name}': line '{line}' has no item name.");
            return null;
        }
        return item;
    }

    private static void AddPlainStep(List<string> lines, List<string> gives, List<TextBoxData> steps) {
        if(lines.Count == 0) return;
        TextBoxData step = new TextBoxData {
            option = false,
            lines = lines.ToArray(),
            giveItems = gives.ToArray(),
        };
        steps.Add(step);
        lines.Clear();
        gives.Clear();
    }

    private static string[] ChopLine(string text, int maxLineLen) {
        List<string> lines = new List<string>(new String[]{ text });

        for(int i = 0; i < lines.Count; i++) {
            string line = lines[i];
            if(line.Length <= maxLineLen) continue;
            int splitI = maxLineLen;
            for(int j = maxLineLen - 1; j > 0; j--) {
                if(line.Substring(j, 1).Equals(" ")) {
                    splitI = j;
                    break;
                }
            }
            lines[i] = line.Substring(0, splitI);
            int restStart = line.Substring(splitI, 1).Equals(" ") ? splitI + 1 : splitI;
            string rest = line.Substring(restStart).TrimStart();
            if(rest.Length > 0) lines.Insert(i + 1, rest);
        }

        return lines.ToArray();
    }
}

public struct TextBoxData {
    public bool option;
    public string[] lines;
    public string[] nextFiles;
    public string[] giveItems;
    public string requestItem;
    public bool hasMusic;
    public float musicValence;
    public float musicArousal;
}
