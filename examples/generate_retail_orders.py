"""Regenerate the fictional retail dataset. No real customers or orders."""
import csv
import random
from pathlib import Path

rng = random.Random(24)
columns = ["Order date", "Channel", "Region", "Product", "Units", "Discount",
           "Revenue", "Delivery days", "Rating", "Returned"]
rows = []
for month, volume in enumerate([65, 87, 76, 90, 108, 95, 115, 103, 127, 111, 142, 169], 1):
    for i in range(volume):
        channel = rng.choices(["Online", "Retail", "Partner"], [53, 30, 17])[0]
        region = rng.choice(["North", "South", "East", "West"])
        product, price = rng.choice([("Audio", 84), ("Home", 65), ("Office", 49), ("Travel", 78)])
        units = rng.randint(1, 5)
        discount = rng.choice([0, 0, 5, 10, 15])
        revenue = round(units * price * (1 - discount / 100) * rng.uniform(.9, 1.1), 2)
        if rng.random() < .012:
            revenue *= 5
        days = rng.randint(1, 7)
        rating = max(1, min(5, round(5.6 - .33 * days + rng.gauss(0, .74))))
        returned = "Yes" if rng.random() < (.49 if rating <= 3 else .06) else "No"
        row = [f"2025-{month:02d}-{rng.randint(1,28):02d}", channel, region, product,
               units, discount, f"{revenue:.2f}", days, rating, returned]
        for j in [2, 5, 7, 8]:
            if rng.random() < .048:
                row[j] = ""
        rows.append(row)

rows += rng.sample(rows, 12)
rows.sort(key=lambda row: row[0])
with Path(__file__).with_name("retail_orders.csv").open("w", newline="", encoding="utf8") as f:
    out = csv.writer(f, lineterminator="\n")
    out.writerow(columns)
    out.writerows(rows)
