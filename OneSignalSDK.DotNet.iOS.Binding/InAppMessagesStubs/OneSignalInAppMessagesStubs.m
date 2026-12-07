// The binding declares these classes and the static registrar links them by symbol on device builds.
// They live in OneSignalInAppMessages.framework, so apps that exclude it link these empty classes instead.
#import <Foundation/Foundation.h>

@interface OSInAppMessage : NSObject
@end
@implementation OSInAppMessage
@end

@interface OSInAppMessageClickEvent : NSObject
@end
@implementation OSInAppMessageClickEvent
@end

@interface OSInAppMessageClickResult : NSObject
@end
@implementation OSInAppMessageClickResult
@end

@interface OSInAppMessageDidDismissEvent : NSObject
@end
@implementation OSInAppMessageDidDismissEvent
@end

@interface OSInAppMessageDidDisplayEvent : NSObject
@end
@implementation OSInAppMessageDidDisplayEvent
@end

@interface OSInAppMessageTag : NSObject
@end
@implementation OSInAppMessageTag
@end

@interface OSInAppMessageWillDismissEvent : NSObject
@end
@implementation OSInAppMessageWillDismissEvent
@end

@interface OSInAppMessageWillDisplayEvent : NSObject
@end
@implementation OSInAppMessageWillDisplayEvent
@end
