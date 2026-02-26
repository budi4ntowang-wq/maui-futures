const { createApp, ref, reactive, onMounted, computed } = Vue;

const app = createApp({
    setup() {
        // State
        const selectedSymbol = ref('BTCUSDT');
        const symbols = ref([
            'BTCUSDT', 'ETHUSDT', 'BNBUSDT', 'SOLUSDT', 
            'ADAUSDT', 'DOTUSDT', 'AVAXUSDT', 'MATICUSDT'
        ]);
        const loading = ref(false);
        const aiLoading = ref(false);
        const isConnected = ref(true);
        const lastUpdated = ref('Never');

        // Market Data
        const marketData = reactive({
            symbol: '',
            price: 0,
            change24h: 0,
            changePercent: 0,
            volume24h: 0,
            high24h: 0,
            low24h: 0,
            timestamp: 0
        });

        // AI Analysis
        const aiAnalysis = reactive({
            trend: '',
            sentiment: '',
            confidence: 0,
            keyFactors: [],
            summary: ''
        });

        // Formatters
        const formatPrice = (price) => {
            if (!price) return '0.00';
            return price.toLocaleString('en-US', {
                minimumFractionDigits: 2,
                maximumFractionDigits: price < 1 ? 6 : 2
            });
        };

        const formatVolume = (volume) => {
            if (!volume) return '0';
            if (volume >= 1e9) return (volume / 1e9).toFixed(2) + 'B';
            if (volume >= 1e6) return (volume / 1e6).toFixed(2) + 'M';
            if (volume >= 1e3) return (volume / 1e3).toFixed(2) + 'K';
            return volume.toFixed(2);
        };

        // Methods
        const refreshData = async () => {
            loading.value = true;
            try {
                if (window.dotNetInterop) {
                    const result = await window.dotNetInterop.invoke('getMarketData', selectedSymbol.value);
                    if (result && result.data) {
                        updateMarketData(result.data);
                    }
                } else {
                    // Fallback: simulate data
                    simulateMarketData();
                }
                lastUpdated.value = new Date().toLocaleTimeString();
                isConnected.value = true;
            } catch (error) {
                console.error('Error refreshing data:', error);
                isConnected.value = false;
            } finally {
                loading.value = false;
            }
        };

        const getAiAnalysis = async () => {
            aiLoading.value = true;
            try {
                if (window.dotNetInterop) {
                    const marketDataStr = JSON.stringify(marketData);
                    const result = await window.dotNetInterop.invoke('getAiAnalysis', marketDataStr);
                    if (result && result.data) {
                        updateAiAnalysis(result.data);
                    }
                } else {
                    // Fallback: simulate AI analysis
                    simulateAiAnalysis();
                }
            } catch (error) {
                console.error('Error getting AI analysis:', error);
            } finally {
                aiLoading.value = false;
            }
        };

        const onSymbolChange = () => {
            refreshData();
        };

        const updateMarketData = (data) => {
            marketData.symbol = data.symbol || selectedSymbol.value;
            marketData.price = data.price || 0;
            marketData.change24h = data.change24h || 0;
            marketData.changePercent = data.changePercent || 0;
            marketData.volume24h = data.volume24h || 0;
            marketData.high24h = data.high24h || 0;
            marketData.low24h = data.low24h || 0;
            marketData.timestamp = data.timestamp || Date.now();
        };

        const updateAiAnalysis = (data) => {
            aiAnalysis.trend = data.trend || '';
            aiAnalysis.sentiment = data.sentiment || '';
            aiAnalysis.confidence = data.confidence || 0;
            aiAnalysis.keyFactors = data.keyFactors || [];
            aiAnalysis.summary = data.summary || '';
        };

        // Simulation methods for development
        const simulateMarketData = () => {
            const basePrices = {
                'BTCUSDT': 65000,
                'ETHUSDT': 3500,
                'BNBUSDT': 600,
                'SOLUSDT': 150,
                'ADAUSDT': 0.5,
                'DOTUSDT': 7,
                'AVAXUSDT': 35,
                'MATICUSDT': 0.7
            };

            const basePrice = basePrices[selectedSymbol.value] || 100;
            const variation = (Math.random() - 0.5) * 0.02;
            const price = basePrice * (1 + variation);

            updateMarketData({
                symbol: selectedSymbol.value,
                price: price,
                change24h: price * variation,
                changePercent: variation * 100,
                volume24h: Math.random() * 1000000000,
                high24h: price * 1.02,
                low24h: price * 0.98,
                timestamp: Date.now()
            });
        };

        const simulateAiAnalysis = () => {
            const trends = ['Uptrend', 'Downtrend', 'Sideways'];
            const sentiments = ['Bullish', 'Bearish', 'Neutral'];
            
            updateAiAnalysis({
                trend: trends[Math.floor(Math.random() * trends.length)],
                sentiment: sentiments[Math.floor(Math.random() * sentiments.length)],
                confidence: Math.floor(Math.random() * 30) + 60,
                keyFactors: [
                    'Volume analysis shows increased activity',
                    'Price action indicates momentum shift',
                    'Support/Resistance levels tested'
                ],
                summary: `AI analysis for ${selectedSymbol.value} suggests monitoring key support levels. Current market conditions indicate potential volatility. Consider risk management strategies.`
            });
        };

        // Receive data from .NET
        window.receiveFromDotNet = (data) => {
            try {
                const parsed = JSON.parse(data);
                if (parsed.type === 'marketData') {
                    updateMarketData(parsed.data);
                } else if (parsed.type === 'aiAnalysis') {
                    updateAiAnalysis(parsed.data);
                }
            } catch (error) {
                console.error('Error parsing data from .NET:', error);
            }
        };

        // Lifecycle
        onMounted(() => {
            refreshData();
            // Auto refresh every 30 seconds
            setInterval(refreshData, 30000);
        });

        return {
            selectedSymbol,
            symbols,
            loading,
            aiLoading,
            isConnected,
            lastUpdated,
            marketData,
            aiAnalysis,
            formatPrice,
            formatVolume,
            refreshData,
            getAiAnalysis,
            onSymbolChange
        };
    }
});

// Use Quasar
app.use(Quasar, {
    config: {
        brand: {
            primary: '#667eea',
            secondary: '#764ba2',
            accent: '#00d084',
            dark: '#1a1a2e',
            positive: '#00d084',
            negative: '#ff4757',
            info: '#3498db',
            warning: '#f1c40f'
        }
    }
});

// Mount
app.mount('#app');
