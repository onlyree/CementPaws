// Small macOS bridge. Only levels, button state and physical key states leave it.
#import <Cocoa/Cocoa.h>
#import <CoreAudio/CoreAudio.h>
#import <CoreAudio/AudioHardwareTapping.h>
#import <CoreAudio/CATapDescription.h>
#import <stdatomic.h>
#import <math.h>

int PawAccess(int request) {
    if (CGPreflightListenEventAccess()) return 1;
    if (request) return CGRequestListenEventAccess();
    return 0;
}
void PawOpenPrivacy(void) {
    [[NSWorkspace sharedWorkspace] openURL:[NSURL URLWithString:
        @"x-apple.systempreferences:com.apple.preference.security?Privacy_ListenEvent"]];
}
void PawKeys(unsigned char *down) {
    for (int i=0; i<128; ++i)
        down[i]=CGEventSourceKeyState(kCGEventSourceStateCombinedSessionState,(CGKeyCode)i);
}
int PawMouse(double *x, double *y, unsigned int *scroll) {
    NSPoint pos=[NSEvent mouseLocation];
    *x=pos.x;
    *y=NSMaxY([NSScreen screens].firstObject.frame)-pos.y;
    *scroll=CGEventSourceCounterForEventType(kCGEventSourceStateCombinedSessionState,kCGEventScrollWheel);
    return (int)([NSEvent pressedMouseButtons] & 31);
}
void PawOverlay(int through, int top) {
    for(NSWindow *w in NSApp.windows) {
        if (![w.title isEqualToString:@"CementPaws • 水泥猫"]) continue;
        w.ignoresMouseEvents=through!=0;
        w.hasShadow=NO;
        w.level=top?NSFloatingWindowLevel:NSNormalWindowLevel;
        w.collectionBehavior=NSWindowCollectionBehaviorCanJoinAllSpaces|
            NSWindowCollectionBehaviorFullScreenAuxiliary|NSWindowCollectionBehaviorIgnoresCycle;
    }
}
int PawFullscreen(void) {
    if(NSApp.active)return 0;
    pid_t front=NSWorkspace.sharedWorkspace.frontmostApplication.processIdentifier;
    // Query bounds only. No screenshots, pixel data, or accessibility access.
    NSArray *list=CFBridgingRelease(CGWindowListCopyWindowInfo(kCGWindowListOptionOnScreenOnly|
        kCGWindowListExcludeDesktopElements,kCGNullWindowID));
    for(NSDictionary *info in list) {
        if([info[(id)kCGWindowOwnerPID] intValue]!=front || [info[(id)kCGWindowLayer] intValue]!=0)continue;
        CGRect box;
        if(!CGRectMakeWithDictionaryRepresentation((__bridge CFDictionaryRef)info[(id)kCGWindowBounds],&box))continue;
        for(NSWindow *w in NSApp.windows) {
            if(![w.title isEqualToString:@"CementPaws • 水泥猫"] || !w.screen)continue;
            NSRect rect=w.screen.frame;
            rect.origin.y=NSMaxY(NSScreen.screens.firstObject.frame)-NSMaxY(rect);
            if(CGRectContainsRect(box,rect))return 1;
        }
    }
    return 0;
}
void PawClick(int tone,int volume){
    NSArray *names=@[@"Tink",@"Pop",@"Morse"];
    NSSound *s=[NSSound soundNamed:names[MAX(0,MIN(2,tone))]];
    if(s.playing)[s stop];
    s.volume=volume/100.0f;
    [s play];
}

static AudioObjectID tap=0,device=0;
static AudioDeviceIOProcID io=NULL;
static _Atomic(float) peak=0;
static OSStatus LevelIO(AudioDeviceID dev, const AudioTimeStamp *now,
    const AudioBufferList *in, const AudioTimeStamp *inTime,
    AudioBufferList *out, const AudioTimeStamp *outTime, void *data) {
    if (!in)return noErr;
    float level=0;
    for(UInt32 i=0;i<in->mNumberBuffers;i++){
        const AudioBuffer *b=&in->mBuffers[i];
        const float *p=b->mData;
        if(p) for(UInt32 j=0;j<b->mDataByteSize/sizeof(float);j++)level=fmaxf(level,fabsf(p[j]));
    }
    float last=atomic_load(&peak);
    while(level>last && !atomic_compare_exchange_weak(&peak,&last,level)) {}
    return noErr;
}
float PawPeak(void) { return atomic_exchange(&peak,0); }
void PawStopAudio(void) {
    if(io) {AudioDeviceStop(device,io);AudioDeviceDestroyIOProcID(device,io);io=NULL;}
    if(device){AudioHardwareDestroyAggregateDevice(device);device=0;}
    if(@available(macOS 14.2,*))if(tap){AudioHardwareDestroyProcessTap(tap);tap=0;}
    atomic_store(&peak,0);
}
int PawStartAudio(void) {
    PawStopAudio();
    if (@available(macOS 14.2,*)) {
        CATapDescription *desc=[[CATapDescription alloc] initStereoGlobalTapButExcludeProcesses:@[]];
        desc.name=@"CementPaws";
        [desc setPrivate:YES];
        if(AudioHardwareCreateProcessTap(desc,&tap)!=noErr)return 0;
        NSDictionary *config=@{
            @kAudioAggregateDeviceNameKey:@"CementPaws level meter",
            @kAudioAggregateDeviceUIDKey:NSUUID.UUID.UUIDString,
            @kAudioAggregateDeviceIsPrivateKey:@YES,
            @kAudioAggregateDeviceTapAutoStartKey:@YES,
            @kAudioAggregateDeviceTapListKey:@[@{@kAudioSubTapUIDKey:desc.UUID.UUIDString}]
        };
        if(AudioHardwareCreateAggregateDevice((__bridge CFDictionaryRef)config,&device)==noErr &&
           AudioDeviceCreateIOProcID(device,LevelIO,NULL,&io)==noErr &&
           AudioDeviceStart(device,io)==noErr)return 1;
        PawStopAudio();
    }
    return 0;
}
