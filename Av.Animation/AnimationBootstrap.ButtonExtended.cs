using Av.Animation.Core.Model;
using Av.Animation.Core.Registry;

namespace Av.Animation;

public static partial class AnimationBootstrap
{
 private static void InjectExtendedButtonTransitions(InMemoryTransitionRegistry registry)
 {
 void Add(string name, TransitionDescriptor descriptor)
 {
 if (!registry.TryGet(name, out _)) registry.AddOrReplace(descriptor);
 }
 // ScaleX / ScaleY independent
 Add("Button.PressScaleX", TransitionDescriptorFactory.Single("Button.PressScaleX", new TransitionStep(TransitionKind.ScaleX, "Button.Press", "Accelerate")));
 Add("Button.PressScaleY", TransitionDescriptorFactory.Single("Button.PressScaleY", new TransitionStep(TransitionKind.ScaleY, "Button.Press", "Accelerate")));
 Add("Button.HoverScaleX", TransitionDescriptorFactory.Single("Button.HoverScaleX", new TransitionStep(TransitionKind.ScaleX, "Button.Hover", "AccelerateDecelerate")));
 Add("Button.HoverScaleY", TransitionDescriptorFactory.Single("Button.HoverScaleY", new TransitionStep(TransitionKind.ScaleY, "Button.Hover", "AccelerateDecelerate")));

 // Opacity variations
 Add("Button.HoverOpacity", TransitionDescriptorFactory.Single("Button.HoverOpacity", new TransitionStep(TransitionKind.Opacity, "Button.Hover", "Linear")));
 Add("Button.FadeIn", TransitionDescriptorFactory.Single("Button.FadeIn", new TransitionStep(TransitionKind.Opacity, "Button.Press", "AccelerateDecelerate", null,0,1)));
 Add("Button.FadeOut", TransitionDescriptorFactory.Single("Button.FadeOut", new TransitionStep(TransitionKind.Opacity, "Button.Release", "Decelerate", null,1,0)));

 // Elevation variations
 Add("Button.HoverElevation", TransitionDescriptorFactory.Single("Button.HoverElevation", new TransitionStep(TransitionKind.Elevation, "Button.Hover", "AccelerateDecelerate")));
 Add("Button.PressElevation", TransitionDescriptorFactory.Single("Button.PressElevation", new TransitionStep(TransitionKind.Elevation, "Button.Press", "Accelerate")));

 // Translate X/Y
 Add("Button.ShiftRight", TransitionDescriptorFactory.Single("Button.ShiftRight", new TransitionStep(TransitionKind.TranslateX, "Button.Press", "AccelerateDecelerate", null,0,8)));
 Add("Button.ShiftLeft", TransitionDescriptorFactory.Single("Button.ShiftLeft", new TransitionStep(TransitionKind.TranslateX, "Button.Release", "Decelerate", null,0,-8)));
 Add("Button.NudgeUp", TransitionDescriptorFactory.Single("Button.NudgeUp", new TransitionStep(TransitionKind.TranslateY, "Button.Hover", "Linear", null,0,-4)));
 Add("Button.NudgeDown", TransitionDescriptorFactory.Single("Button.NudgeDown", new TransitionStep(TransitionKind.TranslateY, "Button.HoverLeave", "Linear", null,0,4)));

 // Rotate
 Add("Button.RotateIn", TransitionDescriptorFactory.Single("Button.RotateIn", new TransitionStep(TransitionKind.Rotate, "Button.Press", "Accelerate", null,0,10)));
 Add("Button.RotateOut", TransitionDescriptorFactory.Single("Button.RotateOut", new TransitionStep(TransitionKind.Rotate, "Button.Release", "Decelerate", null,10,0)));

 // Margin (keyframes multi-channel example)
 var marginFrames = new[]{
 new TransitionKeyframe(0,0, new double[]{4,8,4,8}),
 new TransitionKeyframe(1,0, new double[]{12,16,12,16})
 };
 Add("Button.HoverMargin", TransitionDescriptorFactory.Single("Button.HoverMargin", new TransitionStep(TransitionKind.Margin, "Button.Hover", "Linear", null, null, null, marginFrames)));

 // CornerRadius (keyframes multi-channel)
 var radiusFrames = new[]{
 new TransitionKeyframe(0,0, new double[]{4,4,4,4}),
 new TransitionKeyframe(1,0, new double[]{12,12,12,12})
 };
 Add("Button.HoverCornerRadius", TransitionDescriptorFactory.Single("Button.HoverCornerRadius", new TransitionStep(TransitionKind.CornerRadius, "Button.Hover", "AccelerateDecelerate", null, null, null, radiusFrames)));

 // Color (background)
 Add("Button.HoverBackground", TransitionDescriptorFactory.Single("Button.HoverBackground", new TransitionStep(TransitionKind.Color, "Button.Hover", "Linear", "Av.Color.Button.HoverBackground")));
 Add("Button.PressBackground", TransitionDescriptorFactory.Single("Button.PressBackground", new TransitionStep(TransitionKind.Color, "Button.Press", "Accelerate", "Av.Color.Button.PressBackground")));

 // Pulsate explicit descriptor (infinite repeat) using RepeatCount = -1
 Add("Button.AttentionPulsate", TransitionDescriptorFactory.Single("Button.AttentionPulsate", new TransitionStep(TransitionKind.Pulsate, "Button.Press", "AccelerateDecelerate", null,1,null, null, DelayMs:0, RepeatCount:-1)));

 // Ripple explicit descriptor
 Add("Button.AttentionRipple", TransitionDescriptorFactory.Single("Button.AttentionRipple", new TransitionStep(TransitionKind.Ripple, "Button.Press", "Linear")));
 }
}
