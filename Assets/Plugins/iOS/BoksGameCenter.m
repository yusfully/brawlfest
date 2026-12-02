// Boks Parti: Game Center liderlik tablosu. Unity'ye "BoksGameCenter" nesnesiyle haber verir.
#import <Foundation/Foundation.h>
#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

extern void UnitySendMessage(const char *obj, const char *method, const char *msg);
extern UIViewController *UnityGetGLViewController(void);

@interface BoksGameCenter : NSObject <GKGameCenterControllerDelegate>
@property (nonatomic, strong) UIViewController *signIn;
@end

@implementation BoksGameCenter
+ (instancetype)shared { static BoksGameCenter *s; static dispatch_once_t o; dispatch_once(&o, ^{ s = [BoksGameCenter new]; }); return s; }

static void GCSend(const char *method, NSString *msg) { UnitySendMessage("BoksGameCenter", method, msg ? msg.UTF8String : ""); }

- (void)auth
{
    GKLocalPlayer.localPlayer.authenticateHandler = ^(UIViewController *vc, NSError *error) {
        if (vc != nil) { self.signIn = vc; GCSend("OnAuth", @"0|Game Center'a giriş yap"); return; }
        if (GKLocalPlayer.localPlayer.isAuthenticated) GCSend("OnAuth", [@"1|" stringByAppendingString:GKLocalPlayer.localPlayer.displayName ?: @""]);
        else GCSend("OnAuth", [@"0|" stringByAppendingString:error.localizedDescription ?: @"Game Center kapalı"]);
    };
}

- (void)report:(NSInteger)value board:(NSString *)board
{
    if (!GKLocalPlayer.localPlayer.isAuthenticated) return;
    if (@available(iOS 14.0, *))
        [GKLeaderboard submitScore:value context:0 player:GKLocalPlayer.localPlayer leaderboardIDs:@[board] completionHandler:^(NSError *e) {
            if (e) GCSend("OnFailed", e.localizedDescription);
        }];
}

- (void)show:(NSString *)board
{
    UIViewController *root = UnityGetGLViewController();
    if (!GKLocalPlayer.localPlayer.isAuthenticated)
    {
        if (self.signIn) { [root presentViewController:self.signIn animated:YES completion:nil]; self.signIn = nil; }
        else GCSend("OnFailed", @"Ayarlar > Game Center'dan giriş yap");
        return;
    }
    GKGameCenterViewController *vc;
    if (@available(iOS 14.0, *))
        vc = [[GKGameCenterViewController alloc] initWithLeaderboardID:board playerScope:GKLeaderboardPlayerScopeGlobal timeScope:GKLeaderboardTimeScopeAllTime];
    else
        vc = [GKGameCenterViewController new];
    vc.gameCenterDelegate = self;
    [root presentViewController:vc animated:YES completion:nil];
}

- (void)gameCenterViewControllerDidFinish:(GKGameCenterViewController *)vc { [vc dismissViewControllerAnimated:YES completion:nil]; }
@end

void BoksGC_Auth(void) { [[BoksGameCenter shared] auth]; }
void BoksGC_Report(const char *board, int value) { [[BoksGameCenter shared] report:value board:[NSString stringWithUTF8String:board]]; }
void BoksGC_Show(const char *board) { [[BoksGameCenter shared] show:[NSString stringWithUTF8String:board]]; }
