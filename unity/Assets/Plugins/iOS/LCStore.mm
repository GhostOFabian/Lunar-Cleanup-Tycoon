// Lunar Cleanup – In-App-Käufe über StoreKit (Fabian 02.12.). Keine Fremd-SDKs, keine Datensammlung.
// Rückmeldungen per UnitySendMessage an „LCApple“ (LunarCleanup.Core.AppleBridge):
//   OnStoreProducts  "id\tPreis\nid\tPreis…"      (leer = Store nicht erreichbar)
//   OnStorePurchased "id|transaktion|wiederhergestellt(0/1)"  → C# vergibt und ruft LC_StoreFinish(transaktion)
//   OnStoreFailed    "id|abgebrochen(0/1)|Meldung"
//   OnStoreRestore   "1" fertig / "0|Meldung"
#import <Foundation/Foundation.h>
#import <StoreKit/StoreKit.h>

extern void UnitySendMessage(const char* obj, const char* method, const char* msg);
static void LCS(const char* m, NSString* s) { UnitySendMessage("LCApple", m, (s ?: @"").UTF8String); }

@interface LCStoreObs : NSObject <SKProductsRequestDelegate, SKPaymentTransactionObserver>
@property (nonatomic, strong) NSMutableDictionary<NSString*, SKProduct*>* products;
@property (nonatomic, strong) NSMutableDictionary<NSString*, SKPaymentTransaction*>* pending;
@property (nonatomic, strong) SKProductsRequest* req;
@end

@implementation LCStoreObs
- (instancetype)init { if ((self = [super init])) { _products = [NSMutableDictionary new]; _pending = [NSMutableDictionary new]; } return self; }
- (void)productsRequest:(SKProductsRequest*)request didReceiveResponse:(SKProductsResponse*)response
{
    NSMutableArray* lines = [NSMutableArray new];
    for (SKProduct* p in response.products)
    {
        self.products[p.productIdentifier] = p;
        NSNumberFormatter* f = [NSNumberFormatter new]; f.numberStyle = NSNumberFormatterCurrencyStyle; f.locale = p.priceLocale;
        [lines addObject:[NSString stringWithFormat:@"%@\t%@", p.productIdentifier, [f stringFromNumber:p.price] ?: @""]];
    }
    for (NSString* bad in response.invalidProductIdentifiers) NSLog(@"LC Store: unbekanntes Produkt %@", bad);
    LCS("OnStoreProducts", [lines componentsJoinedByString:@"\n"]);
}
- (void)request:(SKRequest*)request didFailWithError:(NSError*)error { NSLog(@"LC Store: %@", error); LCS("OnStoreProducts", @""); }
- (void)paymentQueue:(SKPaymentQueue*)queue updatedTransactions:(NSArray<SKPaymentTransaction*>*)transactions
{
    for (SKPaymentTransaction* t in transactions)
    {
        NSString* pid = t.payment.productIdentifier ?: @"";
        switch (t.transactionState)
        {
            case SKPaymentTransactionStatePurchased:
            case SKPaymentTransactionStateRestored:
            {
                NSString* tid = t.transactionIdentifier ?: [[NSUUID UUID] UUIDString];
                self.pending[tid] = t;
                LCS("OnStorePurchased", [NSString stringWithFormat:@"%@|%@|%d", pid, tid, t.transactionState == SKPaymentTransactionStateRestored ? 1 : 0]);
                break;
            }
            case SKPaymentTransactionStateFailed:
            {
                BOOL cancel = t.error.code == SKErrorPaymentCancelled;
                LCS("OnStoreFailed", [NSString stringWithFormat:@"%@|%d|%@", pid, cancel ? 1 : 0, t.error.localizedDescription ?: @""]);
                [queue finishTransaction:t];
                break;
            }
            default: break; // Purchasing / Deferred: warten
        }
    }
}
- (void)paymentQueueRestoreCompletedTransactionsFinished:(SKPaymentQueue*)queue { LCS("OnStoreRestore", @"1"); }
- (void)paymentQueue:(SKPaymentQueue*)queue restoreCompletedTransactionsFailedWithError:(NSError*)error { LCS("OnStoreRestore", [NSString stringWithFormat:@"0|%@", error.localizedDescription ?: @""]); }
@end

static LCStoreObs* gStore = nil;

extern "C" void LC_StoreInit(const char* idsCsv)
{
    if (!gStore) { gStore = [LCStoreObs new]; [[SKPaymentQueue defaultQueue] addTransactionObserver:gStore]; }
    NSString* csv = idsCsv ? [NSString stringWithUTF8String:idsCsv] : @"";
    NSSet* ids = [NSSet setWithArray:[csv componentsSeparatedByString:@","]];
    gStore.req = [[SKProductsRequest alloc] initWithProductIdentifiers:ids]; gStore.req.delegate = gStore; [gStore.req start];
}
extern "C" bool LC_StoreCanPay(void) { return [SKPaymentQueue canMakePayments]; }
extern "C" bool LC_StoreBuy(const char* pid)
{
    if (!gStore || !pid) return false; SKProduct* p = gStore.products[[NSString stringWithUTF8String:pid]]; if (!p) return false;
    [[SKPaymentQueue defaultQueue] addPayment:[SKPayment paymentWithProduct:p]]; return true;
}
extern "C" void LC_StoreRestore(void) { if (gStore) [[SKPaymentQueue defaultQueue] restoreCompletedTransactions]; }
extern "C" void LC_StoreFinish(const char* tid)
{
    if (!gStore || !tid) return; NSString* k = [NSString stringWithUTF8String:tid]; SKPaymentTransaction* t = gStore.pending[k];
    if (t) { [[SKPaymentQueue defaultQueue] finishTransaction:t]; [gStore.pending removeObjectForKey:k]; }
}
