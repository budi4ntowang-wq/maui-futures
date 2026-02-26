/**
 * MauiFutures - JSInterop Bridge
 * Handles communication between JavaScript and C# MAUI backend
 */

const MauiInterop = {
    // Callback storage
    _callbacks: {},
    _eventHandlers: {},
    
    // Ready state
    _isReady: false,
    _readyCallbacks: [],
    
    /**
     * Check if running inside MAUI WebView
     */
    isMaui() {
        return typeof window.mauiBridge !== 'undefined' || 
               typeof window.chrome !== 'undefined' && window.chrome.webview;
    },
    
    /**
     * Initialize interop - called when WebView is ready
     */
    ready() {
        this._isReady = true;
        this._readyCallbacks.forEach(cb => cb());
        this._readyCallbacks = [];
        
        // Trigger ready event
        this.triggerEvent('interopReady', { timestamp: Date.now() });
    },
    
    /**
     * Register callback for when interop is ready
     */
    onReady(callback) {
        if (this._isReady) {
            callback();
        } else {
            this._readyCallbacks.push(callback);
        }
    },
    
    /**
     * Call C# method
     */
    async call(action, payload = null) {
        const payloadStr = payload ? JSON.stringify(payload) : '{}';
        
        try {
            // Android bridge
            if (window.mauiBridge && typeof window.mauiBridge.call === 'function') {
                const result = window.mauiBridge.call(action, payloadStr);
                return this.parseResult(result);
            }
            
            // Windows WebView2
            if (window.chrome && window.chrome.webview) {
                const result = await window.chrome.webview.hostObjects.mauiBridge.Call(action, payloadStr);
                return this.parseResult(result);
            }
            
            // iOS/macOS - use message handler
            if (window.webkit && window.webkit.messageHandlers && window.webkit.messageHandlers.mauiBridge) {
                return new Promise((resolve, reject) => {
                    const callbackId = this.generateCallbackId();
                    this._callbacks[callbackId] = { resolve, reject };
                    
                    window.webkit.messageHandlers.mauiBridge.postMessage({
                        action,
                        payload: payloadStr,
                        callbackId
                    });
                });
            }
            
            // Fallback - simulate for development
            console.warn('MauiInterop: No bridge available, using simulation mode');
            return this.simulateCall(action, payload);
        } catch (error) {
            console.error('MauiInterop error:', error);
            throw error;
        }
    },
    
    /**
     * Parse C# result
     */
    parseResult(result) {
        if (typeof result === 'string') {
            try {
                return JSON.parse(result);
            } catch {
                return result;
            }
        }
        return result;
    },
    
    /**
     * Generate unique callback ID
     */
    generateCallbackId() {
        return `cb_${Date.now()}_${Math.random().toString(36).substr(2, 9)}`;
    },
    
    /**
     * Handle callback from C# (for iOS/macOS)
     */
    handleCallback(callbackId, result, error) {
        const callback = this._callbacks[callbackId];
        if (callback) {
            if (error) {
                callback.reject(error);
            } else {
                callback.resolve(this.parseResult(result));
            }
            delete this._callbacks[callbackId];
        }
    },
    
    /**
     * Register event handler for C# events
     */
    onEvent(eventName, handler) {
        if (!this._eventHandlers[eventName]) {
            this._eventHandlers[eventName] = [];
        }
        this._eventHandlers[eventName].push(handler);
    },
    
    /**
     * Unregister event handler
     */
    offEvent(eventName, handler) {
        if (this._eventHandlers[eventName]) {
            this._eventHandlers[eventName] = this._eventHandlers[eventName]
                .filter(h => h !== handler);
        }
    },
    
    /**
     * Trigger event - called from C#
     */
    triggerEvent(eventName, data) {
        const handlers = this._eventHandlers[eventName];
        if (handlers) {
            handlers.forEach(handler => {
                try {
                    handler(data);
                } catch (error) {
                    console.error(`Event handler error for ${eventName}:`, error);
                }
            });
        }
    },
    
    // ========================================
    // API Convenience Methods
    // ========================================
    
    /**
     * Get Klines/Candlestick data
     */
    async getKlines(symbol, interval = '1h', limit = 500) {
        return this.call('getKlines', { symbol, interval, limit });
    },
    
    /**
     * Get account information
     */
    async getAccountInfo() {
        return this.call('getAccountInfo');
    },
    
    /**
     * Get current positions
     */
    async getPositions() {
        return this.call('getPositions');
    },
    
    /**
     * Place order
     */
    async placeOrder(symbol, side, type, quantity, price = null, stopPrice = null, options = {}) {
        return this.call('placeOrder', {
            symbol,
            side,
            type,
            quantity,
            price,
            stopPrice,
            ...options
        });
    },
    
    /**
     * Cancel order
     */
    async cancelOrder(symbol, orderId) {
        return this.call('cancelOrder', { symbol, orderId });
    },
    
    /**
     * Get AI market analysis
     */
    async analyzeMarket(symbol, data = null) {
        return this.call('analyzeMarket', { symbol, data });
    },
    
    /**
     * Get trading signal
     */
    async getSignal(symbol, timeframe = '1h') {
        return this.call('getSignal', { symbol, timeframe });
    },
    
    /**
     * HTTP GET request
     */
    async httpGet(url, headers = null) {
        return this.call('httpGet', { url, headers });
    },
    
    /**
     * HTTP POST request
     */
    async httpPost(url, body, headers = null) {
        return this.call('httpPost', { url, body, headers });
    },
    
    // ========================================
    // Simulation Mode (for development/testing)
    // ========================================
    
    simulateCall(action, payload) {
        console.log(`[Simulate] ${action}`, payload);
        
        switch (action) {
            case 'getKlines':
                return this.simulateKlines(payload);
            case 'getAccountInfo':
                return this.simulateAccountInfo();
            case 'getPositions':
                return this.simulatePositions();
            case 'getSignal':
                return this.simulateSignal(payload);
            case 'analyzeMarket':
                return this.simulateAnalysis(payload);
            case 'placeOrder':
                return this.simulateOrder(payload);
            case 'cancelOrder':
                return { success: true, orderId: payload?.orderId };
            default:
                return { error: `Unknown action: ${action}` };
        }
    },
    
    simulateKlines(payload) {
        const count = payload?.limit || 100;
        const klines = [];
        let price = 50000 + Math.random() * 10000;
        
        for (let i = 0; i < count; i++) {
            const change = (Math.random() - 0.5) * 500;
            const open = price;
            const close = price + change;
            const high = Math.max(open, close) + Math.random() * 100;
            const low = Math.min(open, close) - Math.random() * 100;
            
            klines.push({
                openTime: Date.now() - (count - i) * 3600000,
                open,
                high,
                low,
                close,
                volume: Math.random() * 1000
            });
            
            price = close;
        }
        
        return klines;
    },
    
    simulateAccountInfo() {
        return {
            totalWalletBalance: 10000 + Math.random() * 5000,
            totalUnrealizedProfit: (Math.random() - 0.5) * 500,
            assets: [
                { asset: 'USDT', walletBalance: 10000 }
            ]
        };
    },
    
    simulatePositions() {
        return [];
    },
    
    simulateSignal(payload) {
        const rsi = 30 + Math.random() * 40;
        const trend = Math.random() > 0.5 ? 'BULLISH' : Math.random() > 0.5 ? 'BEARISH' : 'NEUTRAL';
        const price = 50000 + Math.random() * 10000;
        
        return {
            symbol: payload?.symbol || 'BTCUSDT',
            timeframe: payload?.timeframe || '1h',
            currentPrice: price,
            signalType: rsi < 35 ? 'BUY' : rsi > 65 ? 'SELL' : 'HOLD',
            trend,
            rsi,
            sma20: price * 0.99,
            sma50: price * 0.98,
            ema12: price * 1.01,
            ema26: price * 0.99,
            atr: 500,
            entryPrice: price,
            stopLoss: trend === 'BULLISH' ? price * 0.98 : price * 1.02,
            takeProfit1: trend === 'BULLISH' ? price * 1.02 : price * 0.98,
            takeProfit2: trend === 'BULLISH' ? price * 1.03 : price * 0.97,
            takeProfit3: trend === 'BULLISH' ? price * 1.05 : price * 0.95,
            strength: 50 + Math.random() * 30,
            reason: trend === 'BULLISH' ? 'Uptrend confirmed; RSI favorable' : 
                    trend === 'BEARISH' ? 'Downtrend confirmed; RSI favorable' : 
                    'No clear signal - waiting for confirmation'
        };
    },
    
    simulateAnalysis(payload) {
        return {
            symbol: payload?.symbol || 'BTCUSDT',
            trend: Math.random() > 0.5 ? 'BULLISH' : 'BEARISH',
            volatility: 0.3 + Math.random() * 0.4,
            support: 48000 + Math.random() * 2000,
            resistance: 52000 + Math.random() * 2000,
            signal: Math.random() > 0.6 ? 'BUY' : Math.random() > 0.6 ? 'SELL' : 'HOLD',
            confidence: 50 + Math.random() * 30
        };
    },
    
    simulateOrder(payload) {
        return {
            orderId: Math.floor(Math.random() * 100000000),
            symbol: payload?.symbol,
            status: 'NEW',
            type: payload?.type,
            side: payload?.side,
            price: payload?.price,
            origQty: payload?.quantity,
            executedQty: 0
        };
    }
};

// Global event handler called from C#
window.mauiInterop = {
    ready: () => MauiInterop.ready(),
    onEvent: (eventName, data) => MauiInterop.triggerEvent(eventName, data),
    handleCallback: (callbackId, result, error) => MauiInterop.handleCallback(callbackId, result, error)
};

// Export for module usage
if (typeof module !== 'undefined' && module.exports) {
    module.exports = MauiInterop;
}
