using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Mobile;
using Blackwood.Net;
using Blackwood.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Blackwood.Story
{
    public sealed class ChildConversationUI : MonoBehaviour
    {
        private PlayerInteractor interactor;
        private StoryChildWisp speaker;
        private RectTransform dialog;
        private TMP_InputField input;
        private Button touchAsk;

        private void OnEnable() => ModalUI.CloseAllRequested += Close;

        private void OnDisable()
        {
            ModalUI.CloseAllRequested -= Close;
            Close();
            if (touchAsk != null) Destroy(touchAsk.gameObject);
        }

        private void Update()
        {
            if (ServerBootstrap.IsRequested) return;
            if (speaker != null)
            {
                if (!ChildConversation.CanAsk(speaker) || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                    Close();
                return;
            }

            if (interactor == null) interactor = FindFirstObjectByType<PlayerInteractor>();
            var target = interactor != null ? interactor.Current as StoryChildWisp : null;
            bool canAsk = !ModalUI.IsAnyOpen && !PlayerState.IsHiding && ChildConversation.CanAsk(target);
            if (canAsk && Keyboard.current?.qKey.wasPressedThisFrame == true)
            {
                Open(target);
                return;
            }
            if (MobileControls.Enabled)
            {
                if (canAsk && touchAsk == null)
                {
                    touchAsk = UIKit.ActionButton(UIKit.TopLayer, Loc.Pick("Hỏi em…", "Ask…"), OpenTarget,
                        width: 220f, height: 92f, goName: "Btn_AskChild");
                    var rect = (RectTransform)touchAsk.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.43f);
                    rect.anchoredPosition = Vector2.zero;
                }
                if (touchAsk != null) touchAsk.gameObject.SetActive(canAsk);
            }
        }

        private void OpenTarget()
        {
            if (interactor != null) Open(interactor.Current as StoryChildWisp);
        }

        private void Open(StoryChildWisp wisp)
        {
            if (!ChildConversation.CanAsk(wisp) || ModalUI.IsAnyOpen) return;
            speaker = wisp;
            if (touchAsk != null) touchAsk.gameObject.SetActive(false);
            ModalUI.Open(this);

            dialog = UIKit.Card(UIKit.TopLayer, "BW_AskChild", Vector2.one * 0.5f, Vector2.one * 0.5f,
                new Vector2(-360f, -144f), new Vector2(360f, 144f), UIKit.Panel, UIKit.Border);
            dialog.GetComponent<Image>().raycastTarget = true;
            var title = UIFactory.Rect("Title", dialog, new Vector2(0f, 1f), Vector2.one,
                new Vector2(26f, -76f), new Vector2(-26f, -20f));
            var child = M0SliceController.Instance.GetChildDef(wisp.ChildKey);
            string name = child == null ? wisp.ChildKey : child.shortName;
            UIKit.Label(title, Loc.Pick($"Hỏi {name}", $"Ask {name}"), 34f, UIKit.Gold,
                TextAlignmentOptions.Center, bold: true);

            var entry = UIFactory.Panel("Question", dialog, UIKit.PanelSoft, new Vector2(0f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(32f, -35f), new Vector2(-32f, 33f));
            var textArea = UIFactory.Rect("TextArea", entry.transform, Vector2.zero, Vector2.one,
                new Vector2(16f, 4f), new Vector2(-16f, -4f));
            textArea.gameObject.AddComponent<RectMask2D>();
            var text = UIKit.Label(textArea, "", 27f, UIKit.Ink, TextAlignmentOptions.MidlineLeft);
            text.richText = false;
            var placeholder = UIKit.Label(textArea, Loc.Pick("Nhập câu hỏi…", "Type a question…"),
                27f, UIKit.Dim, TextAlignmentOptions.MidlineLeft);
            input = entry.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = textArea;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.fontAsset = text.font;
            input.pointSize = 27f;
            input.characterLimit = ChildConversationPrompt.QuestionLimit;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.keyboardType = TouchScreenKeyboardType.Default;
            input.shouldHideSoftKeyboard = false;
            input.onSubmit.AddListener(_ => Submit());

            var cancel = (RectTransform)UIKit.ActionButton(dialog, Loc.Pick("Đóng", "Close"), Close,
                width: 208f, height: 66f, goName: "Btn_CloseQuestion").transform;
            cancel.anchoredPosition = new Vector2(-120f, -93f);
            var send = (RectTransform)UIKit.ActionButton(dialog, Loc.Pick("Gửi", "Send"), Submit, primary: true,
                width: 208f, height: 66f, goName: "Btn_SendQuestion").transform;
            send.anchoredPosition = new Vector2(120f, -93f);
            if (!MobileControls.Enabled)
            {
                input.Select();
                input.ActivateInputField();
            }
        }

        private void Submit()
        {
            if (input == null) return;
            string question = ChildConversationPrompt.CleanQuestion(input.text);
            if (question.Length == 0) return;
            var wisp = speaker;
            Close();
            if (!ChildConversation.CanAsk(wisp)) return;
            if (!NetPlayerProxy.TryAskChild(wisp, question)) ChildConversation.AskSolo(wisp, question);
        }

        private void Close()
        {
            speaker = null;
            if (input != null) input.DeactivateInputField();
            input = null;
            if (dialog != null)
            {
                dialog.gameObject.SetActive(false);
                Destroy(dialog.gameObject);
            }
            dialog = null;
            ModalUI.Close(this);
        }
    }
}
