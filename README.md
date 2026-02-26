# MauiFutures - .NET MAUI Hybrid Trading Terminal

A cross-platform trading terminal built with .NET MAUI Hybrid, featuring Vue.js 3 + Quasar (UMD) frontend for Binance Futures trading.

## Project Structure

```
MauiFutures/
├── MauiFutures.sln                    # Visual Studio Solution
├── MauiFutures/
│   ├── MauiFutures.csproj             # MAUI Project file
│   ├── App.xaml(.cs)                  # Application entry point
│   ├── MainPage.xaml(.cs)             # Main page with WebView
│   ├── MauiProgram.cs                 # Dependency Injection setup
│   │
│   ├── Services/
│   │   ├── IHttpService.cs            # HTTP service interface
│   │   ├── HttpService.cs             # HTTP client implementation
│   │   ├── IBinanceService.cs         # Binance API interface
│   │   ├── BinanceService.cs          # Binance Futures API client
│   │   ├── IAiService.cs              # AI service interface
│   │   └── AiService.cs               # Trading analysis service
│   │
│   ├── Platforms/
│   │   ├── Android/
│   │   │   ├── AndroidManifest.xml
│   │   │   └── MainActivity.cs
│   │   ├── iOS/
│   │   │   ├── AppDelegate.cs
│   │   │   ├── Info.plist
│   │   │   └── Program.cs
│   │   ├── MacCatalyst/
│   │   │   └── Program.cs
│   │   └── Windows/
│   │       ├── App.xaml(.cs)
│   │
│   ├── Assets/wwwroot/
│   │   ├── index.html                 # Vue.js + Quasar app
│   │   └── js/
│   │       ├── app.js                 # Vue application
│   │       └── interop.js             # JSInterop bridge
│   │
│   └── Resources/
│       ├── AppIcon/
│       ├── Splash/
│       ├── Fonts/
│       └── Images/
```

## Features

### Services

#### HttpService
- HTTP GET/POST with custom headers
- HMAC-SHA256 signature for Binance API authentication
- Error handling and response parsing

#### BinanceService
- Get Klines/Candlestick data
- Get Account Information
- Get Position Information
- Place/Cancel Orders
- Get Market Data (Prices, Order Book, Funding Rate)

#### AiService
- Technical Analysis (RSI, MACD, SMA, EMA, Bollinger Bands, ATR)
- Market Trend Detection
- Trading Signal Generation
- Stop Loss & Take Profit Calculation
- Risk Assessment

### Frontend (Vue.js + Quasar)

- Real-time price display
- Technical indicators panel
- Trading signal recommendations
- Position management
- Quick trade execution
- Settings configuration

## JSInterop Communication

### JavaScript → C# Calls

```javascript
// Get klines data
const klines = await MauiInterop.getKlines('BTCUSDT', '1h', 500);

// Get trading signal
const signal = await MauiInterop.getSignal('BTCUSDT', '1h');

// Place order
const result = await MauiInterop.placeOrder(symbol, side, type, quantity, price);
```

### C# → JavaScript Events

```csharp
// Send data from C# to JavaScript
mainPage.SendToJs("priceUpdate", jsonData);
```

## Prerequisites

- .NET 8 SDK
- Visual Studio 2022 or JetBrains Rider
- Android SDK (for Android development)
- Xcode (for iOS/macOS development)
- Windows 10/11 (for Windows development)

## Building

```bash
# Restore packages
dotnet restore

# Build for Android
dotnet build -f net8.0-android

# Build for iOS
dotnet build -f net8.0-ios

# Build for Windows
dotnet build -f net8.0-windows10.0.19041.0
```

## Configuration

### API Credentials

Set your Binance API credentials in the app settings:

1. Open the app
2. Tap the Settings button
3. Enter your API Key and Secret
4. Toggle "Use Testnet" for testing

**⚠️ Security Note:** Never share your API keys. Use testnet for development.

### Supported Platforms

| Platform | Minimum Version | Target Version |
|----------|----------------|----------------|
| Android | 21 (Lollipop) | 34 |
| iOS | 11.0 | Latest |
| macOS | 13.1 | Latest |
| Windows | 10.0.17763 | 10.0.19041 |

## Architecture

This project follows a hybrid architecture pattern:

1. **Backend (C#/.NET MAUI)**
   - Native platform integration
   - Service layer with dependency injection
   - Binance API communication
   - Technical analysis algorithms

2. **Frontend (Vue.js + Quasar UMD)**
   - Loaded in WebView
   - Communicates via JSInterop
   - Responsive trading UI
   - Real-time data updates

## License

MIT License

## Contributing

1. Fork the repository
2. Create a feature branch
3. Commit your changes
4. Push to the branch
5. Create a Pull Request
