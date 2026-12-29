// Offline experiment only. One shared Walk_Loop, 65 joints, 41 samples at 30 Hz.
#include <acl/decompression/decompress.h>
#include <rtm/quatf.h>
#include <rtm/vector4f.h>

struct Writer : acl::track_writer {
    float *out;
    void RTM_SIMD_CALL write_rotation(uint32_t i, rtm::quatf_arg0 r) { rtm::quat_store(r,out+i*12); }
    void RTM_SIMD_CALL write_translation(uint32_t i, rtm::vector4f_arg0 t) { rtm::vector_store3(t,out+i*12+4); }
    void RTM_SIMD_CALL write_scale(uint32_t i, rtm::vector4f_arg0 s) { rtm::vector_store3(s,out+i*12+8); }
};
alignas(64) static unsigned char encoded[256*1024];
alignas(64) static float output[120*65*12];
extern "C" void *input_ptr() { return encoded; }
extern "C" float *output_ptr() { return output; }
extern "C" float decompress(float t,int count) {
    acl::decompression_context<acl::default_transform_decompression_settings> context;
    context.initialize(*reinterpret_cast<const acl::compressed_tracks *>(encoded));
    Writer w;
    for(int i=0;i<count;i++) {
        float phase=t+i*.137f;
        context.seek(count==1?t:(phase-__builtin_floorf(phase))*(4.f/3.f),acl::sample_rounding_policy::none);
        w.out=output+i*65*12;
        context.decompress_tracks(w);
    }
    return output[0];
}

#ifdef COMPRESS
#include <acl/core/ansi_allocator.h>
#include <acl/compression/compress.h>
#include <cstdio>
int main() {
    static float keys[41][65][12];
    if(fread(keys,1,sizeof(keys),stdin)!=sizeof(keys)) return 1;
    acl::ansi_allocator allocator;
    acl::track_array_qvvf tracks(allocator,65);
    for(unsigned i=0;i<65;i++) {
        acl::track_desc_transformf desc;
        desc.output_index=i;
        desc.precision=0.00001f;
        auto track=acl::track_qvvf::make_reserve(desc,allocator,41,30.f);
        for(int j=0;j<41;j++){
            const float *p=keys[j][i];
            track[j].rotation=rtm::quat_normalize(rtm::quat_load(p));
            track[j].translation=rtm::vector_load3(p+4);
            track[j].scale=rtm::vector_load3(p+8);
        }
        tracks[i]=std::move(track);
    }
    auto settings=acl::get_default_compression_settings();
    acl::qvvf_transform_error_metric metric;
    settings.error_metric=&metric;
    acl::output_stats stats;
    acl::compressed_tracks *clip=nullptr;
    auto err=acl::compress_track_list(allocator,tracks,settings,clip,stats);
    if(err.any()){ fprintf(stderr,"%s\n",err.c_str()); return 2; }
    const auto size=clip->get_size();
    if(size>sizeof(encoded) || fwrite(clip,1,size,stdout)!=size) return 3;
    allocator.deallocate(clip,size);
}
#endif
