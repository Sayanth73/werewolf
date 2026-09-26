#import <AVFoundation/AVFoundation.h>
#include <atomic>
#include <stdint.h>

// Packed token/status makes publication indivisible across AVFoundation's callback
// queue and Unity's main thread. Token 0 means no outstanding request.
static std::atomic<uint64_t> currentToken(0);
static std::atomic<uint64_t> completed(0);

extern "C" int ww_voice_authorization_status(void)
{
    @autoreleasepool {
        return (int)[AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeAudio];
    }
}

extern "C" void ww_voice_request(uint64_t token)
{
    if (token == 0 || token > (UINT64_MAX >> 2)) return;
    currentToken.store(token, std::memory_order_release);
    completed.store(0, std::memory_order_release);
    @autoreleasepool {
        [AVCaptureDevice requestAccessForMediaType:AVMediaTypeAudio completionHandler:^(BOOL granted) {
            (void)granted;
            if (currentToken.load(std::memory_order_acquire) != token) return;
            uint64_t value = (token << 2) | (uint64_t)ww_voice_authorization_status();
            completed.store(value, std::memory_order_release);
        }];
    }
}

extern "C" int ww_voice_poll(uint64_t *token, int *status)
{
    if (!token || !status) return 0;
    uint64_t value = completed.exchange(0, std::memory_order_acq_rel);
    if (value == 0) return 0;
    *token = value >> 2;
    *status = (int)(value & 3);
    return 1;
}

extern "C" void ww_voice_cancel(uint64_t token)
{
    uint64_t expected = token;
    currentToken.compare_exchange_strong(expected, 0, std::memory_order_acq_rel);
    completed.store(0, std::memory_order_release);
}
