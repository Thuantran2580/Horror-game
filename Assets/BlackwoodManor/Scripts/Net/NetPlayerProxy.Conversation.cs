using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Story;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackwood.Net
{
    public partial class NetPlayerProxy
    {
        private bool answeringQuestion;
        private float nextQuestionAt;

        public static bool TryAskChild(StoryChildWisp wisp, string question)
        {
            if (CoopSessionManager.Instance?.IsListening != true) return false;
            var proxy = NetStorySync.LocalPlayer;
            if (proxy != null && proxy.IsSpawned && !proxy.IsDown && ChildConversation.CanAsk(wisp))
                proxy.AskChildRpc(SceneInteractionId.For(wisp), question, Loc.IsEnglish);
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void AskChildRpc(string id, string question, bool english)
        {
            if (!IsServer || IsDown || IsHidingFromPeake || !GameFlow.IsPlaying || answeringQuestion ||
                Time.unscaledTime < nextQuestionAt || id == null || id.Length > 512 || question == null ||
                question.Length > ChildConversationPrompt.QuestionLimit) return;
            var wisp = SceneInteractionId.Resolve(id, SceneManager.GetActiveScene()) as StoryChildWisp;
            if (!ChildConversation.CanAsk(wisp) || InReach(wisp) == null) return;
            question = ChildConversationPrompt.CleanQuestion(question);
            if (question.Length == 0) return;

            var ctrl = M0SliceController.Instance;
            var loop = ctrl.Loop;
            int day = loop.currentDay;
            answeringQuestion = true;
            StartCoroutine(ChildConversation.Answer(ctrl, wisp.ChildKey, question, english, (answer, elapsed, fallback) =>
            {
                answeringQuestion = false;
                nextQuestionAt = Time.unscaledTime + 1f;
                if (IsSpawned && !IsDown && GameFlow.IsPlaying && ctrl.Loop == loop && loop.currentDay == day &&
                    loop.IsNight && !ctrl.IsCampaignEnded && !loop.IsChildFreed(wisp.ChildKey))
                    ChildAnswerRpc(answer, elapsed, fallback);
            }));
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void ChildAnswerRpc(string answer, long elapsed, bool fallback)
        {
            if (GameFlow.IsPlaying && !IsDown) ChildConversation.Present(answer, elapsed, fallback);
        }
    }
}
