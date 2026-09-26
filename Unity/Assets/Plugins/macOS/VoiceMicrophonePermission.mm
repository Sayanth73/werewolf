#import <AVFoundation/AVFoundation.h>
#include <atomic>
#include <stdint.h>

// One atomic word owns both the token and result. Low bits are 0 while pending,
// 1..4 after completion (AVAuthorizationStatus + 1). A stale callback or cancel
// cannot change the state after another token has replaced it.
static std::atomic<uint64_t> state(0);

extern "C" int ww_voice_authorization_status(void)
{
    @autoreleasepool {
        return (int)[AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeAudio];
    }
}

extern "C" void ww_voice_request(uint64_t token)
{
    if (token == 0 || token > (UINT64_MAX >> 3)) return;
    state.store(token << 3, std::memory_order_release);
    @autoreleasepool {
        [AVCaptureDevice requestAccessForMediaType:AVMediaTypeAudio completionHandler:^(BOOL granted) {
            (void)granted;
            uint64_t expected = token << 3;
            uint64_t value = expected | ((uint64_t)ww_voice_authorization_status() + 1);
            state.compare_exchange_strong(expected, value, std::memory_order_acq_rel);
        }];
    }
}

extern "C" int ww_voice_poll(uint64_t *token, int *status)
{
    if (!token || !status) return 0;
    uint64_t value = state.load(std::memory_order_acquire);
    while ((value & 7) != 0) {
        if (state.compare_exchange_weak(value, 0, std::memory_order_acq_rel)) {
            *token = value >> 3;
            *status = (int)((value & 7) - 1);
            return 1;
        }
    }
    return 0;
}

extern "C" void ww_voice_cancel(uint64_t token)
{
    uint64_t value = state.load(std::memory_order_acquire);
    while ((value >> 3) == token && value != 0)
        if (state.compare_exchange_weak(value, 0, std::memory_order_acq_rel)) return;
}
