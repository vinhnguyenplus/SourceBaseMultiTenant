//using Aliyun.Acs.Core;
//using Aliyun.Acs.Core.Auth.Sts;
//using Aliyun.Acs.Core.Exceptions;
//using Aliyun.Acs.Core.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VOL.Core.CacheManager;
using VOL.Core.Filters;
using VOL.Core.Services;
using VOL.Core.Utilities;

namespace VOL.WebApi.Controllers.OSS
{
    /// <summary>
    /// neuget包aliyun-net-sdk-core
    /// </summary>
    [JWTAuthorize, ApiController]
    [Route("api/alioss")]
    public class AliOSSController : Controller
    {
        private ICacheService _cache { get; set; }
        public AliOSSController(ICacheService cache)
        {
            _cache = cache;
        }
    
        [Route("getAccessToken"), HttpGet]
        public object GetAccessToken()
        {
            return Content("");
        }
    }
}
