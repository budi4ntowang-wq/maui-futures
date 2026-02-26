/**
 * MauiFutures JavaScript Interop Layer
 * Handles communication between .NET MAUI WebView and JavaScript
 */

(function() {
    'use strict';

    // Interop namespace
    window.MauiFutures = window.MauiFutures || {};

    /**
     * Main interop object for .NET communication
     */
    window.dotNetInterop = {
        /**
         * Invoke a method in .NET from JavaScript
         * @param {string} methodName - Name of the method to invoke
         * @param {...any} args - Arguments to pass to the method
         * @returns {Promise<any>}
         */
        invoke: function(methodName, ...args) {
            return new Promise((resolve, reject) => {
                try {
                    // Check if running in MAUI WebView
                    if (window.chrome && window.chrome.webview) {
                        // Windows WebView2
                        window.chrome.webview.postMessage({
                            method: methodName,
                            args: args
                        });
                        resolve({ success: true, method: methodName });
                    } else if (window.webkit && window.webkit.messageHandlers) {
                        // iOS WKWebView
                        window.webkit.messageHandlers.dotNetInterop.postMessage({
                            method: methodName,
                            args: args
                        });
                        resolve({ success: true, method: methodName });
                    } else if (window.Android) {
                        // Android WebView
                        window.Android.invokeMethod(methodName, JSON.stringify(args));
                        resolve({ success: true, method: methodName });
                    } else {
                        // Fallback for browser/development
                        console.log('[Interop] Method called:', methodName, args);
                        handleLocalMethod(methodName, args, resolve, reject);
                    }
                } catch (error) {
                    console.error('[Interop] Error invoking method:', error);
                    reject(error);
                }
            });
        },

        /**
         * Register a callback for .NET to call
         * @param {string} name - Callback name
         * @param {Function} callback - Callback function
         */
        registerCallback: function(name, callback) {
            window.MauiFutures.callbacks = window.MauiFutures.callbacks || {};
            window.MauiFutures.callbacks[name] = callback;
        },

        /**
         * Unregister a callback
         * @param {string} name - Callback name
         */
        unregisterCallback: function(name) {
            if (window.MauiFutures.callbacks) {
                delete window.MauiFutures.callbacks[name];
            }
        }
    };

    /**
     * Handle local method calls (for browser development)
     */
    function handleLocalMethod(methodName, args, resolve, reject) {
        // Simulate responses for development
        switch (methodName) {
            case 'getMarketData':
                simulateMarketData(args[0], resolve);
                break;
            case 'getAiAnalysis':
                simulateAiAnalysis(args[0], resolve);
                break;
            default:
                resolve({ status: 'simulated', method: methodName });
        }
    }

    /**
     * Simulate market data for development
     */
    function simulateMarketData(symbol, resolve) {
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

        const basePrice = basePrices[symbol] || 100;
        const variation = (Math.random() - 0.5) * 0.02;
        const price = basePrice * (1 + variation);

        resolve({
            success: true,
            data: {
                symbol: symbol,
                price: price,
                change24h: price * variation,
                changePercent: (variation * 100).toFixed(2),
                volume24h: Math.random() * 1000000000,
                high24h: price * 1.02,
                low24h: price * 0.98,
                timestamp: Date.now()
            }
        });
    }

    /**
     * Simulate AI analysis for development
     */
    function simulateAiAnalysis(marketDataStr, resolve) {
        const trends = ['Uptrend', 'Downtrend', 'Sideways'];
        const sentiments = ['Bullish', 'Bearish', 'Neutral'];
        
        resolve({
            success: true,
            data: {
                trend: trends[Math.floor(Math.random() * trends.length)],
                sentiment: sentiments[Math.floor(Math.random() * sentiments.length)],
                confidence: Math.floor(Math.random() * 30) + 60,
                keyFactors: [
                    'Volume analysis shows increased activity',
                    'Price action indicates momentum shift',
                    'Support/Resistance levels tested'
                ],
                summary: 'AI analysis suggests monitoring key support levels. Current market conditions indicate potential volatility. Consider risk management strategies.',
                timestamp: Date.now()
            }
        });
    }

    /**
     * Receive data from .NET
     * This function is called by .NET code
     * @param {string} data - JSON string from .NET
     */
    window.receiveFromDotNet = function(data) {
        try {
            const parsed = typeof data === 'string' ? JSON.parse(data) : data;
            
            // Dispatch to registered callbacks
            if (window.MauiFutures.callbacks && window.MauiFutures.callbacks[parsed.type]) {
                window.MauiFutures.callbacks[parsed.type](parsed.data);
            }

            // Dispatch custom event for Vue/React components
            const event = new CustomEvent('dotnet-message', { detail: parsed });
            window.dispatchEvent(event);

            console.log('[Interop] Received from .NET:', parsed);
        } catch (error) {
            console.error('[Interop] Error processing data from .NET:', error);
        }
    };

    /**
     * Utility functions
     */
    window.MauiFutures.utils = {
        /**
         * Format number as currency
         */
        formatCurrency: function(value, currency = 'USD') {
            return new Intl.NumberFormat('en-US', {
                style: 'currency',
                currency: currency
            }).format(value);
        },

        /**
         * Format number with compact notation
         */
        formatCompact: function(value) {
            return new Intl.NumberFormat('en-US', {
                notation: 'compact'
            }).format(value);
        },

        /**
         * Debounce function
         */
        debounce: function(func, wait) {
            let timeout;
            return function executedFunction(...args) {
                const later = () => {
                    clearTimeout(timeout);
                    func(...args);
                };
                clearTimeout(timeout);
                timeout = setTimeout(later, wait);
            };
        },

        /**
         * Throttle function
         */
        throttle: function(func, limit) {
            let inThrottle;
            return function(...args) {
                if (!inThrottle) {
                    func.apply(this, args);
                    inThrottle = true;
                    setTimeout(() => inThrottle = false, limit);
                }
            };
        }
    };

    /**
     * Storage helper for local data
     */
    window.MauiFutures.storage = {
        set: function(key, value) {
            try {
                localStorage.setItem(`mauifutures_${key}`, JSON.stringify(value));
                return true;
            } catch (e) {
                console.error('[Storage] Error saving:', e);
                return false;
            }
        },

        get: function(key, defaultValue = null) {
            try {
                const item = localStorage.getItem(`mauifutures_${key}`);
                return item ? JSON.parse(item) : defaultValue;
            } catch (e) {
                console.error('[Storage] Error reading:', e);
                return defaultValue;
            }
        },

        remove: function(key) {
            localStorage.removeItem(`mauifutures_${key}`);
        },

        clear: function() {
            Object.keys(localStorage)
                .filter(key => key.startsWith('mauifutures_'))
                .forEach(key => localStorage.removeItem(key));
        }
    };

    console.log('[MauiFutures] Interop layer initialized');
})();
