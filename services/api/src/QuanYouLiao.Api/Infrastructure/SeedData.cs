using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanYouLiao.Api.Domain;

namespace QuanYouLiao.Api.Infrastructure;

public static class SeedData
{
    public static readonly Guid DemoUserId = Guid.Parse("10000000-0000-0000-0000-000000000001");

    public static async Task InitializeAsync(AppDbContext db, ChannelConfigurationProtector channelConfigurationProtector)
    {
        if (db.Database.IsRelational())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }
        await EnsureChannelConfigurationsAsync(db, channelConfigurationProtector);

        if (await db.Users.AnyAsync())
        {
            return;
        }

        var now = DateTime.UtcNow;
        var categories = new[]
        {
            new LotteryCategory { Id = Guid.Parse("20000000-0000-0000-0000-000000000001"), Name = "福彩3D", Slug = "fc3d", SortOrder = 1 },
            new LotteryCategory { Id = Guid.Parse("20000000-0000-0000-0000-000000000002"), Name = "快乐8", Slug = "kl8", SortOrder = 2 },
            new LotteryCategory { Id = Guid.Parse("20000000-0000-0000-0000-000000000003"), Name = "排列3", Slug = "pl3", SortOrder = 3 }
        };

        var articles = new[]
        {
            Article(categories[0].Id, "福彩3D第20260814期精选预测", "fc3d-20260814", 88m, true, 0),
            Article(categories[1].Id, "快乐8趋势与区间分析", "kl8-trend-20260814", 68m, true, 1),
            Article(categories[2].Id, "排列3历史战绩复盘", "pl3-review-20260814", 38m, false, 2),
            Article(categories[0].Id, "福彩3D形态与跨度观察", "fc3d-shape-20260813", 28m, false, 3),
            Article(categories[1].Id, "快乐8近期高频数据汇总", "kl8-data-weekly", 0m, false, 4)
        };

        var albums = new[]
        {
            new Album
            {
                Id = Guid.Parse("40000000-0000-0000-0000-000000000001"),
                Name = "福彩3D月度精选",
                Description = "30天内持续更新福彩3D精选文章。",
                Price = 198m,
                ValidityDays = 30,
                Status = "published"
            },
            new Album
            {
                Id = Guid.Parse("40000000-0000-0000-0000-000000000002"),
                Name = "快乐8七日研判",
                Description = "7天快乐8专题内容与复盘。",
                Price = 128m,
                ValidityDays = 7,
                Status = "published"
            }
        };

        var products = articles.Select((article, index) => new ContentProduct
        {
            Id = Guid.Parse($"50000000-0000-0000-0000-{index + 1:000000000000}"),
            ProductType = "article",
            ReferenceId = article.Id,
            Name = article.Title,
            Price = article.Price,
            ValidityDays = null
        }).Concat(albums.Select((album, index) => new ContentProduct
        {
            Id = Guid.Parse($"50000000-0000-0000-0001-{index + 1:000000000000}"),
            ProductType = "album",
            ReferenceId = album.Id,
            Name = album.Name,
            Price = album.Price,
            ValidityDays = album.ValidityDays
        })).ToArray();

        var user = new User
        {
            Id = DemoUserId,
            Nickname = "微信用户_0826",
            AvatarUrl = "/assets/avatar-demo.png",
            ReferralCode = "QL0826"
        };

        var admin = new AdminUser
        {
            Id = Guid.Parse("60000000-0000-0000-0000-000000000001"),
            Username = "admin",
            DisplayName = "超级管理员",
            RoleCode = "super-admin"
        };
        admin.PasswordHash = new PasswordHasher<AdminUser>().HashPassword(admin, "Admin@123");

        db.Users.Add(user);
        db.OAuthIdentities.Add(new OAuthIdentity
        {
            UserId = user.Id,
            Provider = "wechat",
            ProviderUserId = "dev-openid-0826"
        });
        db.WalletAccounts.Add(new WalletAccount { UserId = user.Id, Balance = 286.50m, PromotionBalance = 286m });
        db.AdminUsers.Add(admin);
        db.LotteryCategories.AddRange(categories);
        db.Articles.AddRange(articles);
        db.Albums.AddRange(albums);
        db.ContentProducts.AddRange(products);
        db.AlbumArticles.AddRange(
            new AlbumArticle { AlbumId = albums[0].Id, ArticleId = articles[0].Id, SortOrder = 1 },
            new AlbumArticle { AlbumId = albums[0].Id, ArticleId = articles[3].Id, SortOrder = 2 },
            new AlbumArticle { AlbumId = albums[1].Id, ArticleId = articles[1].Id, SortOrder = 1 },
            new AlbumArticle { AlbumId = albums[1].Id, ArticleId = articles[4].Id, SortOrder = 2 });
        db.RechargePlans.AddRange(new[] { 68m, 128m, 198m, 398m, 688m, 998m }
            .Select((amount, index) => new RechargePlan { Amount = amount, SortOrder = index + 1 }));
        db.CommissionSettings.Add(new CommissionSetting { Rate = 0.10m, MinimumWithdrawalAmount = 100m });
        db.Faqs.AddRange(
            new Faq { Question = "购买后在哪里查看内容？", Answer = "支付成功后可在“已购文章”中永久查看单篇文章。", SortOrder = 1 },
            new Faq { Question = "专辑有效期如何计算？", Answer = "专辑从支付成功时开始计算，到期后内容会重新锁定。", SortOrder = 2 },
            new Faq { Question = "推广佣金如何提现？", Answer = "达到最低提现金额后提交申请，运营审核并线下打款。", SortOrder = 3 });
        db.CustomerServiceSettings.Add(new CustomerServiceSetting
        {
            WeChatId = "quanyouliao-service",
            QrCodeUrl = "/uploads/customer-service-placeholder.png",
            ServiceHours = "每日 09:00-21:00"
        });
        db.Announcements.Add(new Announcement
        {
            Title = "理性参与提示",
            Content = "预测内容仅供参考，不构成任何保证，请理性参与、量力而行。",
            IsPublished = true
        });

        await db.SaveChangesAsync();
    }

    private static Article Article(Guid categoryId, string title, string slug, decimal price, bool hot, int dayOffset)
    {
        return new Article
        {
            Id = Guid.Parse($"30000000-0000-0000-0000-{dayOffset + 1:000000000000}"),
            CategoryId = categoryId,
            Title = title,
            Slug = slug,
            AuthorName = dayOffset % 2 == 0 ? "全有料研究室" : "陈老师",
            AuthorAvatarUrl = "/assets/author-demo.png",
            Summary = "结合近期数据与历史走势，整理本期值得关注的结构变化。",
            PreviewHtml = "<p>本期关注中段结构，近期形态呈现稳定变化，建议结合历史战绩阅读。</p>",
            ContentHtml = "<h2>完整内容</h2><p>以下内容为付费用户可见的完整数据解读与历史复盘。</p><table><tr><th>期次</th><th>推荐</th><th>结果</th></tr><tr><td>0813</td><td>1 6 8</td><td>命中</td></tr></table><p class=\"disclaimer\">预测内容仅供参考，请理性参与。</p>",
            PurchaseGuide = "<p>购买后即可查看本篇完整预测、历史复盘和数据解读。单篇权益长期有效，已购内容可在“我的 - 已购内容”中重复阅读。</p>",
            PurchaseNotice = "<p>本内容为平台数据整理与趋势分析，仅供娱乐和理性参考，不构成任何投资或中奖保证。请根据自身情况量力而行，确认购买后再继续支付。</p>",
            Price = price,
            Status = "published",
            IsHot = hot,
            ViewCount = 1268 - dayOffset * 93,
            PurchaseCount = 86 - dayOffset * 7,
            PublishedAtUtc = nowUtc().AddDays(-dayOffset)
        };
    }

    private static DateTime nowUtc() => DateTime.UtcNow;

    private static async Task EnsureChannelConfigurationsAsync(
        AppDbContext db,
        ChannelConfigurationProtector channelConfigurationProtector)
    {
        foreach (var definition in ChannelConfigurationCatalog.All)
        {
            var configuration = await db.ChannelConfigurations.FirstOrDefaultAsync(x => x.Code == definition.Code);
            if (configuration is null)
            {
                configuration = new ChannelConfiguration
                {
                    Code = definition.Code,
                    Name = definition.Name,
                    Description = definition.Description,
                    SortOrder = definition.SortOrder
                };
                db.ChannelConfigurations.Add(configuration);
            }
            else
            {
                configuration.Name = definition.Name;
                configuration.Description = definition.Description;
                configuration.SortOrder = definition.SortOrder;
            }

            var existingItems = await db.ChannelConfigurationItems
                .Where(x => x.ChannelConfigurationId == configuration.Id)
                .ToDictionaryAsync(x => x.Key);
            foreach (var itemDefinition in definition.Items)
            {
                if (!existingItems.TryGetValue(itemDefinition.Key, out var item))
                {
                    item = new ChannelConfigurationItem
                    {
                        ChannelConfigurationId = configuration.Id,
                        Key = itemDefinition.Key,
                        Value = channelConfigurationProtector.Encode(itemDefinition.DevelopmentValue, itemDefinition.IsSecret)
                    };
                    db.ChannelConfigurationItems.Add(item);
                }

                item.Label = itemDefinition.Label;
                item.IsSecret = itemDefinition.IsSecret;
                item.IsRequired = itemDefinition.IsRequired;
                item.SortOrder = itemDefinition.SortOrder;
            }
        }

        await db.SaveChangesAsync();
    }
}
