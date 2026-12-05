import { TRADES } from "../data/trades";
import { ServiceCategoryCard } from "./service-category-card";

type CategoryGridProps = {
  /** "popular" shows the 8 most requested trades (homepage); "all" shows every trade. */
  show?: "popular" | "all";
};

export function CategoryGrid({ show = "all" }: CategoryGridProps) {
  const trades = show === "popular" ? TRADES.filter((trade) => trade.popular) : TRADES;
  return (
    <ul className="grid grid-cols-2 gap-3 sm:gap-4 md:grid-cols-3 lg:grid-cols-4">
      {trades.map((trade) => (
        <li key={trade.slug}>
          <ServiceCategoryCard trade={trade} />
        </li>
      ))}
    </ul>
  );
}
