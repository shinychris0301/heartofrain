using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Branding.Fonts {
    // A stroke and lower edge for the remaining uGUI labels. These effects
    // modify vertices only; font, fitting and character spacing stay intact.
    public static class OutlinedUiText {
        public static void Apply(Text label) {
            if (!label) return;
            var color=label.color;
            bool light=color.r*.2126f+color.g*.7152f+color.b*.0722f>.55f;
            var outline=label.GetComponent<Outline>();
            if (!outline) outline=label.gameObject.AddComponent<Outline>();
            outline.effectColor=light?new Color32(7,49,60,240):new Color32(255,240,188,235);
            float width=Mathf.Clamp(label.fontSize*.065f,.7f,1.5f);
            outline.effectDistance=new Vector2(width,-width);
            outline.useGraphicAlpha=true;
            Shadow shadow=null;
            foreach (var candidate in label.GetComponents<Shadow>())
                if (!(candidate is Outline)) { shadow=candidate; break; }
            if (!shadow) shadow=label.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color32(3,22,39,65);
            shadow.effectDistance=new Vector2(0,-.65f);
            shadow.useGraphicAlpha=true;
        }

        // For short navigation and chapter headings. Do not change the Text
        // geometry or character spacing; only the generated vertex effects.
        public static void ApplyEmphasis(Text label) {
            if (!label) return;
            Apply(label);
            float width=Mathf.Clamp(label.fontSize*.085f,1.35f,2f);
            label.GetComponent<Outline>().effectDistance=new Vector2(width,-width);
            foreach (var shadow in label.GetComponents<Shadow>()) {
                if (shadow is Outline) continue;
                shadow.effectColor=new Color32(3,22,39,110);
                shadow.effectDistance=new Vector2(0,-1.1f);
                break;
            }
        }

        public static void ApplyModal(Text label) {
            if (!label) return;
            Apply(label);
            float width=Mathf.Clamp(label.fontSize*.075f,.9f,1.65f);
            label.GetComponent<Outline>().effectDistance=new Vector2(width,-width);
            foreach (var shadow in label.GetComponents<Shadow>()) {
                if (shadow is Outline) continue;
                shadow.effectColor=new Color32(3,22,39,80);
                shadow.effectDistance=new Vector2(0,-.8f);
                break;
            }
        }

        // For action text inside the compact Journey and gameplay dialogs.
        // Keep a visible edge, but do not let the stroke or lower shadow
        // compete with the button artwork. Reuses Apply's existing components.
        public static void ApplySoftAction(Text label) {
            if (!label) return;
            Apply(label);
            var outline=label.GetComponent<Outline>();
            var edge=outline.effectColor;
            edge.a=160f/255f;
            outline.effectColor=edge;
            float width=Mathf.Clamp(label.fontSize*.04f,.55f,.95f);
            outline.effectDistance=new Vector2(width,-width);
            foreach (var shadow in label.GetComponents<Shadow>()) {
                if (shadow is Outline) continue;
                shadow.effectColor=new Color32(3,22,39,35);
                shadow.effectDistance=new Vector2(0,-.4f);
                break;
            }
        }

        // Exported layout labels are siblings of their buttons. Match the
        // action's ID prefix, as the existing button-feedback code does.
        public static void ApplyActionLabels(Dictionary<string,RectTransform> nodes) {
            var actions=new HashSet<string>(StringComparer.Ordinal);
            foreach (var pair in nodes)
                if (pair.Value && pair.Value.GetComponent<Button>()) actions.Add(pair.Key);
            foreach (var pair in nodes) {
                if (!pair.Value) continue;
                var label=pair.Value.GetComponent<Text>();
                if (!label) continue;
                if (pair.Key.StartsWith("nav-",StringComparison.Ordinal) &&
                    pair.Key.EndsWith("-label",StringComparison.Ordinal)) {
                    ApplyEmphasis(label);
                    continue;
                }
                // A row can be clickable as a whole. Its name, rank and
                // score are data, not action lettering.
                if (!pair.Key.EndsWith("-label",StringComparison.Ordinal) &&
                    !pair.Key.EndsWith("-text",StringComparison.Ordinal)) continue;
                for (int cut=pair.Key.LastIndexOf('-');cut>0;cut=pair.Key.LastIndexOf('-',cut-1)) {
                    if (!actions.Contains(pair.Key.Substring(0,cut))) continue;
                    Apply(label);
                    break;
                }
            }
        }

        public static void ApplyNamed(Dictionary<string,RectTransform> nodes,params string[] ids) {
            foreach (var id in ids) {
                RectTransform node;
                if (nodes.TryGetValue(id,out node) && node) Apply(node.GetComponent<Text>());
            }
        }

        public static void ApplyNamedEmphasis(Dictionary<string,RectTransform> nodes,params string[] ids) {
            foreach (var id in ids) {
                RectTransform node;
                if (nodes.TryGetValue(id,out node) && node) ApplyEmphasis(node.GetComponent<Text>());
            }
        }
        public static void ApplyNamedModal(Dictionary<string,RectTransform> nodes,params string[] ids) {
            foreach (var id in ids) {
                RectTransform node;
                if (nodes.TryGetValue(id,out node) && node) ApplyModal(node.GetComponent<Text>());
            }
        }
        public static void ApplyNamedSoftAction(Dictionary<string,RectTransform> nodes,params string[] ids) {
            foreach (var id in ids) {
                RectTransform node;
                if (nodes.TryGetValue(id,out node) && node) ApplySoftAction(node.GetComponent<Text>());
            }
        }
    }
}
