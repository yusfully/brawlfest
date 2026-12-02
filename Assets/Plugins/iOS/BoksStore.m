// Boks Parti: App Store altın paketleri (StoreKit). Unity'ye "BoksStore" nesnesiyle haber verir.
#import <Foundation/Foundation.h>
#import <StoreKit/StoreKit.h>

extern void UnitySendMessage(const char *obj, const char *method, const char *msg);

@interface BoksStore : NSObject <SKProductsRequestDelegate, SKPaymentTransactionObserver>
@property (nonatomic, strong) NSMutableDictionary<NSString *, SKProduct *> *products;
@property (nonatomic, strong) SKProductsRequest *request;
@end

@implementation BoksStore
+ (instancetype)shared { static BoksStore *s; static dispatch_once_t o; dispatch_once(&o, ^{ s = [BoksStore new]; s.products = [NSMutableDictionary new]; }); return s; }

static void Send(const char *method, NSString *msg) { UnitySendMessage("BoksStore", method, msg ? msg.UTF8String : ""); }

- (void)load:(NSString *)csv
{
    if (![SKPaymentQueue.defaultQueue.transactionObservers containsObject:self]) [SKPaymentQueue.defaultQueue addTransactionObserver:self];
    self.request = [[SKProductsRequest alloc] initWithProductIdentifiers:[NSSet setWithArray:[csv componentsSeparatedByString:@","]]];
    self.request.delegate = self;
    [self.request start];
}

- (void)productsRequest:(SKProductsRequest *)request didReceiveResponse:(SKProductsResponse *)response
{
    NSMutableArray *parts = [NSMutableArray new];
    NSNumberFormatter *f = [NSNumberFormatter new];
    f.numberStyle = NSNumberFormatterCurrencyStyle;
    for (SKProduct *p in response.products)
    {
        self.products[p.productIdentifier] = p;
        f.locale = p.priceLocale;
        [parts addObject:[NSString stringWithFormat:@"%@|%@", p.productIdentifier, [f stringFromNumber:p.price]]];
    }
    Send("OnProducts", [parts componentsJoinedByString:@";"]);
}

- (void)request:(SKRequest *)request didFailWithError:(NSError *)error { Send("OnFailed", error.localizedDescription); }

- (void)buy:(NSString *)pid
{
    SKProduct *p = self.products[pid];
    if (p == nil) { Send("OnFailed", @"Ürün bulunamadı"); return; }
    if (![SKPaymentQueue canMakePayments]) { Send("OnFailed", @"Bu cihazda satın alma kapalı"); return; }
    [SKPaymentQueue.defaultQueue addPayment:[SKPayment paymentWithProduct:p]];
}

- (void)paymentQueue:(SKPaymentQueue *)queue updatedTransactions:(NSArray<SKPaymentTransaction *> *)transactions
{
    for (SKPaymentTransaction *t in transactions)
    {
        switch (t.transactionState)
        {
            case SKPaymentTransactionStatePurchased:
                Send("OnBought", t.payment.productIdentifier);
                [queue finishTransaction:t];
                break;
            case SKPaymentTransactionStateFailed:
                Send("OnFailed", t.error.code == SKErrorPaymentCancelled ? @"İptal edildi" : t.error.localizedDescription);
                [queue finishTransaction:t];
                break;
            case SKPaymentTransactionStateRestored:
                Send("OnBought", t.originalTransaction.payment.productIdentifier);
                [queue finishTransaction:t];
                break;
            default: break;
        }
    }
}
@end

void BoksStore_Load(const char *csv) { [[BoksStore shared] load:[NSString stringWithUTF8String:csv]]; }
void BoksStore_Buy(const char *pid) { [[BoksStore shared] buy:[NSString stringWithUTF8String:pid]]; }
void BoksStore_Restore(void) { [SKPaymentQueue.defaultQueue restoreCompletedTransactions]; }
