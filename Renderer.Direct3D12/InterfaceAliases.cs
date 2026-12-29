// The one version of each versioned interface that this project uses. An alias takes precedence over the types from a
// using directive, so the plain name always means the version chosen here. To move to a newer version, change it here.
global using ID3D12Device = Vortice.Direct3D12.ID3D12Device10;
global using ID3D12DeviceRemovedExtendedData = Vortice.Direct3D12.ID3D12DeviceRemovedExtendedData2;
global using ID3D12GraphicsCommandList = Vortice.Direct3D12.ID3D12GraphicsCommandList7;
global using IDXGIAdapter = Vortice.DXGI.IDXGIAdapter1;
global using IDXGIFactory = Vortice.DXGI.IDXGIFactory5;
global using IDXGISwapChain = Vortice.DXGI.IDXGISwapChain3;
