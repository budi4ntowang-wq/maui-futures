/**
 * MauiFutures - Vue.js + Quasar Application
 * Trading Terminal Frontend
 */

const { createApp, ref, computed, onMounted, onUnmounted, watch } = Vue;

const app = createApp({
    setup() {
        // ========================================
        // State
        // ========================================
        
        const loading = ref(false);
        const isConnected = ref(false);
        const selectedSymbol = ref('BTCUSDT');
        const currentPrice = ref(null);
        const previousPrice = ref(null);
        const signal = ref(null);
        const accountInfo = ref(null);
        const positions = ref([]);
        const showSettings = ref(false);
        const showTradeDialog = ref(false);
        const tradeSide = ref('BUY');
        const tradeType = ref('LIMIT');
        const tradeQuantity = ref('0.001');
        const tradePrice = ref('');
        
        const settings = ref({
            apiKey: '',
            apiSecret: '',
            useTestnet: false
        });
        
        const symbolOptions = ref([
            { label: 'BTC/USDT', value: 'BTCUSDT' },
            { label: 'ETH/USDT', value: 'ETHUSDT' },
            { label: 'BNB/USDT', value: 'BNBUSDT' },
            { label: 'SOL/USDT', value: 'SOLUSDT' },
            { label: 'XRP/USDT', value: 'XRPUSDT' },
            { label: 'ADA/USDT', value: 'ADAUSDT' },
            { label: 'DOGE/USDT', value: 'DOGEUSDT' },
            { label: 'DOT/USDT', value: 'DOTUSDT' },
            { label: 'MATIC/USDT', value: 'MATICUSDT' },
            { label: 'LINK/USDT', value: 'LINKUSDT' }
        ]);
        
        // ========================================
        // Computed
        // ========================================
        
        const priceDirection = computed(() => {
            if (!currentPrice.value || !previousPrice.value) return '';
            return currentPrice.value > previousPrice.value ? 'price-up' : 
                   currentPrice.value < previousPrice.value ? 'price-down' : '';
        });
        
        const signalClass = computed(() => {
            if (!signal.value) return 'indicator-neutral';
            const type = signal.value.signalType;
            if (type === 'BUY' || type === 'STRONG_BUY') return 'indicator-bullish';
            if (type === 'SELL' || type === 'STRONG_SELL') return 'indicator-bearish';
            return 'indicator-neutral';
        });
        
        // ========================================
        // Methods
        // ========================================
        
        const formatPrice = (price) => {
            if (price === null || price === undefined) return '-';
            return parseFloat(price).toLocaleString('en-US', {
                minimumFractionDigits: 2,
                maximumFractionDigits: 8
            });
        };
        
        const onSymbolChange = async (symbol) => {
            if (symbol) {
                selectedSymbol.value = symbol.value;
                await refreshData();
            }
        };
        
        const refreshData = async () => {
            loading.value = true;
            try {
                // Get signal
                const signalResult = await MauiInterop.getSignal(selectedSymbol.value);
                if (signalResult && !signalResult.error) {
                    signal.value = signalResult;
                    previousPrice.value = currentPrice.value;
                    currentPrice.value = signalResult.currentPrice;
                }
                
                // Get account info
                const accountResult = await MauiInterop.getAccountInfo();
                if (accountResult && !accountResult.error) {
                    accountInfo.value = accountResult;
                }
                
                // Get positions
                const positionsResult = await MauiInterop.getPositions();
                if (positionsResult && !positionsResult.error) {
                    positions.value = positionsResult;
                }
            } catch (error) {
                console.error('Refresh error:', error);
                Quasar.Notify.create({
                    type: 'negative',
                    message: 'Failed to refresh data: ' + error.message,
                    position: 'top'
                });
            } finally {
                loading.value = false;
            }
        };
        
        const openTrade = (side) => {
            tradeSide.value = side;
            tradePrice.value = currentPrice.value || '';
            showTradeDialog.value = true;
        };
        
        const executeTrade = async () => {
            loading.value = true;
            try {
                const result = await MauiInterop.placeOrder(
                    selectedSymbol.value,
                    tradeSide.value,
                    tradeType.value,
                    parseFloat(tradeQuantity.value),
                    tradeType.value !== 'MARKET' ? parseFloat(tradePrice.value) : null
                );
                
                if (result && !result.error) {
                    Quasar.Notify.create({
                        type: 'positive',
                        message: `Order placed: ${result.orderId}`,
                        position: 'top'
                    });
                    await refreshData();
                } else {
                    throw new Error(result?.error || 'Unknown error');
                }
            } catch (error) {
                Quasar.Notify.create({
                    type: 'negative',
                    message: 'Order failed: ' + error.message,
                    position: 'top'
                });
            } finally {
                loading.value = false;
            }
        };
        
        const saveSettings = () => {
            // Save settings to local storage
            localStorage.setItem('mauiFutures_settings', JSON.stringify(settings.value));
            
            Quasar.Notify.create({
                type: 'info',
                message: 'Settings saved',
                position: 'top'
            });
        };
        
        const loadSettings = () => {
            const saved = localStorage.getItem('mauiFutures_settings');
            if (saved) {
                try {
                    settings.value = JSON.parse(saved);
                } catch (e) {
                    console.error('Failed to load settings:', e);
                }
            }
        };
        
        // ========================================
        // Event Handlers
        // ========================================
        
        const handleInteropReady = () => {
            isConnected.value = true;
            console.log('Interop ready');
            refreshData();
        };
        
        const handlePriceUpdate = (data) => {
            previousPrice.value = currentPrice.value;
            currentPrice.value = data.price;
        };
        
        const handlePositionUpdate = (data) => {
            positions.value = data.positions || [];
        };
        
        // ========================================
        // Lifecycle
        // ========================================
        
        onMounted(() => {
            loadSettings();
            
            // Register event handlers
            MauiInterop.onEvent('interopReady', handleInteropReady);
            MauiInterop.onEvent('priceUpdate', handlePriceUpdate);
            MauiInterop.onEvent('positionUpdate', handlePositionUpdate);
            
            // Check if interop is already ready
            MauiInterop.onReady(() => {
                isConnected.value = true;
                refreshData();
            });
            
            // Start refresh interval
            const interval = setInterval(refreshData, 30000);
            
            onUnmounted(() => {
                clearInterval(interval);
                MauiInterop.offEvent('interopReady', handleInteropReady);
                MauiInterop.offEvent('priceUpdate', handlePriceUpdate);
                MauiInterop.offEvent('positionUpdate', handlePositionUpdate);
            });
        });
        
        // ========================================
        // Return
        // ========================================
        
        return {
            // State
            loading,
            isConnected,
            selectedSymbol,
            currentPrice,
            signal,
            accountInfo,
            positions,
            showSettings,
            showTradeDialog,
            tradeSide,
            tradeType,
            tradeQuantity,
            tradePrice,
            settings,
            symbolOptions,
            
            // Computed
            priceDirection,
            signalClass,
            
            // Methods
            formatPrice,
            onSymbolChange,
            refreshData,
            openTrade,
            executeTrade,
            saveSettings
        };
    }
});

// Use Quasar
app.use(Quasar, {
    config: {
        brand: {
            primary: '#0f4c75',
            secondary: '#3282b8',
            accent: '#bbe1fa',
            positive: '#00c853',
            negative: '#ff1744',
            info: '#2196f3',
            warning: '#ffc107'
        },
        dark: true
    }
});

// Mount app
app.mount('#app');
