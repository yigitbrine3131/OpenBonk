#import <UIKit/UIKit.h>
#import <UniformTypeIdentifiers/UniformTypeIdentifiers.h>

extern "C" void UnitySendMessage(const char *, const char *, const char *);

@interface OpenBonkZipPicker : NSObject <UIDocumentPickerDelegate>
@property(nonatomic, copy) NSString *destinationPath;
@property(nonatomic, copy) NSString *unityObject;
@property(nonatomic, copy) NSString *callback;
@end

@implementation OpenBonkZipPicker
- (void)documentPicker:(UIDocumentPickerViewController *)controller didPickDocumentsAtURLs:(NSArray<NSURL *> *)urls {
    NSURL *source = urls.firstObject;
    if (!source) {
        UnitySendMessage(self.unityObject.UTF8String, self.callback.UTF8String, "");
        return;
    }
    BOOL scoped = [source startAccessingSecurityScopedResource];
    NSError *error = nil;
    NSFileManager *fm = NSFileManager.defaultManager;
    [fm removeItemAtPath:self.destinationPath error:nil];
    BOOL copied = [fm copyItemAtURL:source toURL:[NSURL fileURLWithPath:self.destinationPath] error:&error];
    if (scoped) [source stopAccessingSecurityScopedResource];
    NSString *result = copied ? self.destinationPath : @"";
    UnitySendMessage(self.unityObject.UTF8String, self.callback.UTF8String, result.UTF8String);
}
- (void)documentPickerWasCancelled:(UIDocumentPickerViewController *)controller {
    UnitySendMessage(self.unityObject.UTF8String, self.callback.UTF8String, "");
}
@end

static OpenBonkZipPicker *s_picker;

extern "C" void OpenBonkPresentZipPicker(const char *destination, const char *unityObject, const char *callback) {
    dispatch_async(dispatch_get_main_queue(), ^{
        NSString *dest = [NSString stringWithUTF8String:destination ?: ""];
        UIApplication *application = UIApplication.sharedApplication;

        // Select the foreground scene's key window; UIApplication.keyWindow is
        // deprecated and can return a window belonging to another scene.
        UIWindowScene *activeScene = nil;
        for (UIScene *scene in application.connectedScenes) {
            if (![scene isKindOfClass:[UIWindowScene class]]) continue;
            if (scene.activationState == UISceneActivationStateForegroundActive) {
                activeScene = (UIWindowScene *)scene;
                break;
            }
            if (activeScene == nil && scene.activationState == UISceneActivationStateForegroundInactive)
                activeScene = (UIWindowScene *)scene;
        }

        UIWindow *hostWindow = nil;
        for (UIWindow *window in activeScene.windows) {
            if (window.isKeyWindow) {
                hostWindow = window;
                break;
            }
            if (hostWindow == nil && !window.hidden && window.alpha > 0.0)
                hostWindow = window;
        }

        UIViewController *root = hostWindow.rootViewController;
        while (root.presentedViewController) root = root.presentedViewController;
        if (!root || dest.length == 0) {
            UnitySendMessage(unityObject ?: "OpenBonkLauncher", callback ?: "OnZipPicked", "");
            return;
        }

        s_picker = [OpenBonkZipPicker new];
        s_picker.destinationPath = dest;
        s_picker.unityObject = [NSString stringWithUTF8String:unityObject ?: "OpenBonkLauncher"];
        s_picker.callback = [NSString stringWithUTF8String:callback ?: "OnZipPicked"];

        // Resolve the ZIP UTI from its extension. This avoids depending on
        // UTTypeZipArchive, which is absent from some installed SDK headers.
        UTType *zipType = [UTType typeWithFilenameExtension:@"zip"];
        if (zipType == nil) zipType = UTTypeData;
        UIDocumentPickerViewController *picker =
            [[UIDocumentPickerViewController alloc] initForOpeningContentTypes:@[zipType] asCopy:YES];
        picker.delegate = s_picker;
        picker.allowsMultipleSelection = NO;
        [root presentViewController:picker animated:YES completion:nil];
    });
}
