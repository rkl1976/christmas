import AppKit
import Metal
import QuartzCore

/// One instanced draw per screen. All coordinates are in logical points.
final class FireworkGPU {
    let layer = CAMetalLayer()
    private let queue: MTLCommandQueue
    private let pipeline: MTLRenderPipelineState
    private struct Light {
        var ends, rgba, shape: SIMD4<Float>
    }
    private var lights = [Light]()
    private let slots = DispatchSemaphore(value: 2)
    private let palette: [SIMD4<Float>] = [
        .init(254,156,59,255), .init(255,213,132,255), .init(255,250,229,255),
        .init(255,70,46,255), .init(62,126,255,255)
    ].map { $0 / 255 }

    init?() {
        guard let device = MTLCreateSystemDefaultDevice(), let q = device.makeCommandQueue() else { return nil }
        queue = q
        do {
            let library = try device.makeLibrary(source: Self.shader, options: nil)
            let desc = MTLRenderPipelineDescriptor()
            desc.vertexFunction = library.makeFunction(name: "projectLight")
            desc.fragmentFunction = library.makeFunction(name: "emitLight")
            let target = desc.colorAttachments[0]!
            target.pixelFormat = .bgra8Unorm
            target.isBlendingEnabled = true
            target.sourceRGBBlendFactor = .one
            target.destinationRGBBlendFactor = .one
            target.sourceAlphaBlendFactor = .one
            target.destinationAlphaBlendFactor = .one
            pipeline = try device.makeRenderPipelineState(descriptor: desc)
        } catch {
            ErrorLog.debug("Metal fireworks unavailable: \(error)")
            return nil
        }
        layer.device = device
        layer.isOpaque = false
        layer.pixelFormat = .bgra8Unorm
        layer.actions = ["hidden": NSNull(), "bounds": NSNull(), "position": NSNull()]
        ErrorLog.debug("Metal fireworks ready")
    }

    func add(_ a: CGPoint, _ b: CGPoint, _ radius: F, _ tint: Int, _ alpha: F, halo: Bool = false) {
        lights.append(Light(ends: .init(Float(a.x),Float(a.y),Float(b.x),Float(b.y)),
                            rgba: palette[tint] * Float(max(0, min(1, alpha))),
                            shape: .init(Float(radius), halo ? 1 : 0, 0, 0)))
    }

    func present(_ parent: CALayer, _ scale: F) -> Bool {
        defer { lights.removeAll(keepingCapacity: true) }
        if layer.superlayer == nil {
            layer.frame = parent.bounds
            layer.contentsScale = scale
            layer.drawableSize = CGSize(width: ceil(parent.bounds.width * scale), height: ceil(parent.bounds.height * scale))
            parent.addSublayer(layer)
        }
        guard slots.wait(timeout: .now()) == .success else { return true }
        guard let drawable = layer.nextDrawable(), let cmd = queue.makeCommandBuffer() else {
            slots.signal()
            return false
        }
        let pass = MTLRenderPassDescriptor()
        let color = pass.colorAttachments[0]!
        color.texture = drawable.texture
        color.loadAction = .clear
        color.clearColor = MTLClearColorMake(0,0,0,0)
        color.storeAction = .store
        guard let encoder = cmd.makeRenderCommandEncoder(descriptor: pass) else { slots.signal(); return false }
        if !lights.isEmpty {
            let buffer = lights.withUnsafeBytes { bytes in
                queue.device.makeBuffer(bytes: bytes.baseAddress!, length: bytes.count, options: .storageModeShared)
            }
            guard let buffer else { encoder.endEncoding(); slots.signal(); return false }
            var size = SIMD2<Float>(Float(parent.bounds.width), Float(parent.bounds.height))
            encoder.setRenderPipelineState(pipeline)
            encoder.setVertexBuffer(buffer, offset: 0, index: 0)
            encoder.setVertexBytes(&size, length: 8, index: 1)
            encoder.drawPrimitives(type: .triangle, vertexStart: 0, vertexCount: 6, instanceCount: lights.count)
        }
        encoder.endEncoding()
        cmd.addCompletedHandler { [slots] _ in slots.signal() }
        cmd.present(drawable)
        cmd.commit()
        return true
    }

    private static let shader = """
    #include <metal_stdlib>
    using namespace metal;
    struct Light { float4 ends, rgba, shape; };
    struct V { float4 pos [[position]]; float2 uv; float3 shape; float4 rgba; };
    vertex V projectLight(uint i [[vertex_id]], uint n [[instance_id]],
                          device const Light* lights [[buffer(0)]], constant float2& size [[buffer(1)]]) {
        Light l = lights[n];
        float2 delta = l.ends.zw - l.ends.xy;
        float len = length(delta);
        float2 axis = len > 0.0001 ? delta / len : float2(1,0);
        float pad = l.shape.y > 0 ? l.shape.x : l.shape.x + 5;
        float2 uv = float2((i==1 || i==3 || i==4) ? len+pad : -pad, (i==2 || i>=4) ? pad : -pad);
        float2 p = l.ends.xy + uv.x*axis + uv.y*float2(-axis.y,axis.x);
        V v;
        v.pos = float4(p/size*float2(2,-2)+float2(-1,1),0,1);
        v.uv = uv;
        v.shape = float3(len,l.shape.xy);
        v.rgba = l.rgba;
        return v;
    }
    fragment float4 emitLight(V v [[stage_in]]) {
        float d = length(float2(v.uv.x-clamp(v.uv.x,0.f,v.shape.x),v.uv.y));
        float r = max(0.001f,v.shape.y);
        if (v.shape.z > 0) {
            float t = saturate(d/r);
            float3 rgb = mix(float3(1,1,0.97),float3(1,0.58,0.18),saturate(t*2));
            return float4(rgb,1)*v.rgba.a*(1-t)*(1-t)*exp(-1.6f*t);
        }
        float core = saturate((r-d)*1.5f+0.5f);
        float glow = 0.22f*min(1.f,r)*exp(-0.15f*d*d);
        return v.rgba*(core+glow);
    }
    """
}
