// The operator confirmed the capacity of tanks 1–5 at station 1 only.
const capacities = {1:{1:15000,2:15000,3:15000,4:15000,5:15000}}
export const titleFuel = x => x?.replace(/^Аи-?(\d+)/i,'АИ-$1') || 'Не указано'
export const gradeColor = k => k==='ДТ'?'var(--solo-gold)':k==='АИ-95'?'var(--solo-red)':k==='АИ-92'?'var(--solo-orange)':'#696661'
export const hundredths = value => Math.round(value*100)

export function levels(siteId,tanks){
 return tanks.map(t=>{
  const capacity=t.capacity>0?t.capacity:capacities[siteId]?.[t.number]
  const balance=hundredths(t.start)+hundredths(t.received)+hundredths(t.inDuct)+hundredths(t.surplus)
   -hundredths(t.pumped)-hundredths(t.outDuct)-hundredths(t.loss)
  const fraction=capacity?balance/(capacity*100):null
  return {...t,balance,capacity,fraction,grade:titleFuel(t.fuel)}
 }).sort((a,b)=>a.number-b.number)
}

export function refuels(orders){
 // Only completed orders with actual fuel delivery. Keep TOPAZ amounts, including discounts.
 return orders.filter(o=>o.status===0&&o.volume>0)
  .sort((a,b)=>b.at.localeCompare(a.at)||b.number-a.number)
}

export function totals(rows){
 return rows.reduce((acc,row)=>({
  volume:acc.volume+hundredths(row.volume),amount:acc.amount+hundredths(row.amount)
 }),{volume:0,amount:0})
}
