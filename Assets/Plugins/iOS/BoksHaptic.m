#import <UIKit/UIKit.h>

// Vuruş hissi: hafif / orta / sert dokunsal darbe ve başarı / hata bildirimi.
static UIImpactFeedbackGenerator *gens[3];

void BoksHaptic_Impact(int level)
{
    if (level < 0) level = 0; if (level > 2) level = 2;
    if (gens[level] == nil)
    {
        UIImpactFeedbackStyle st = level == 0 ? UIImpactFeedbackStyleLight : level == 1 ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleHeavy;
        gens[level] = [[UIImpactFeedbackGenerator alloc] initWithStyle:st];
    }
    [gens[level] impactOccurred];
    [gens[level] prepare];
}

void BoksHaptic_Notify(int kind)
{
    static UINotificationFeedbackGenerator *g;
    if (g == nil) g = [[UINotificationFeedbackGenerator alloc] init];
    [g notificationOccurred:(kind == 0 ? UINotificationFeedbackTypeSuccess : kind == 1 ? UINotificationFeedbackTypeWarning : UINotificationFeedbackTypeError)];
}
