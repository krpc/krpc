using System;
using System.Collections.Generic;
using System.Linq;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using KRPC.UI;
using KSA;

namespace KRPC.KSA.UI
{
    /// <summary>
    /// A prompt, drawn by the game as a modal popup with its other popups. Answering closes it.
    /// </summary>
    sealed class PromptPopup : Popup
    {
        readonly string message;
        readonly PopupButton<PromptPopup> [] buttons;
        const float MaxWidth = 500;

        /// <summary>
        /// Open the popup. The first answer is the primary one.
        /// </summary>
        PromptPopup (Prompt prompt)
        {
            message = prompt.Message;
            buttons = prompt.Answers.Select ((answer, i) => CreateButton<PromptPopup> (
                answer.Label, _ => answer.Choose (), i == 0 ? PopupButtonKind.Primary : PopupButtonKind.Neutral)).ToArray ();
        }

        protected override void OnDrawUi ()
        {
            if (!BeginConsoleModalSized (WindowId, "kRPC", Size ()))
                return;
            ConsoleStyle.BeginBody ();
            ConsoleStyle.PushWidgetStyle ();
            CenteredWrappedText (message);
            EndConsoleBody ();
            DrawConsoleButtonRow (this, buttons);
            EndConsoleModal ();
        }

        // As wide as the message or the buttons, up to a limit past which the message wraps.
        // The game grows the height to fit the message, from a single line
        float2 Size ()
        {
            var padding = ConsoleStyle.ContentPaddingPx;
            var buttonsWidth = ImGui.GetStyle ().ItemSpacing.X * (buttons.Length - 1) + 2 * ConsoleStyle.FooterHorizontalPaddingPx;
            for (var i = 0; i < buttons.Length; i++)
                buttonsWidth += buttons [i].ConsoleWidth;
            var width = Math.Max (ImGui.CalcTextSize (message).X + 2 * padding, buttonsWidth);
            width = Math.Min (width, MaxWidth * ImGuiHelper.InterfaceScale);
            var height = ConsoleStyle.TitlebarHeight + ConsoleStyle.FooterHeight + 2 * padding + ImGui.GetTextLineHeight ();
            return new float2 (MathF.Ceiling (width), MathF.Ceiling (height));
        }

        /// <summary>
        /// Shows each open prompt as a popup.
        /// </summary>
        internal sealed class View : IPromptView
        {
            readonly Dictionary<Prompt, PromptPopup> popups = new Dictionary<Prompt, PromptPopup> ();

            public void Open (Prompt prompt)
            {
                popups [prompt] = new PromptPopup (prompt);
            }

            public void Close (Prompt prompt)
            {
                PromptPopup popup;
                if (popups.TryGetValue (prompt, out popup)) {
                    popup.Active = false;
                    popups.Remove (prompt);
                }
            }
        }
    }
}
