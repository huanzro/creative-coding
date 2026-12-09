/* Scene interactions, not raw gestures, own physical feedback. Positions/radii
 * must use the same world-coordinate units. Swept overlap prevents missed fruit
 * when either the character or the scrolling object moves quickly.
 */
'use strict';
(() => {
 const recipes={fruit:{action:'gather',label:'光果成熟'},windbell:{action:'resonance',label:'风铃回应'},flower:{action:'shield',label:'光花开放'},gate:{action:'dash',label:'穿过风门'}};
 function hits(a,b,p,q,r){const x=p.x-a.x,y=p.y-a.y,dx=(q.x-b.x)-x,dy=(q.y-b.y)-y,l=dx*dx+dy*dy,t=l?Math.max(0,Math.min(1,-(x*dx+y*dy)/l)):0;return (x+dx*t)**2+(y+dy*t)**2<=r*r;}
 class SceneInteractions {
  constructor({emit=()=>{},cooldown=900}={}){this.emit=emit;this.cooldown=cooldown;this.reset();}
  reset(){this.used=new Set();this.previous=new Map();this.previousHero=null;this.last=-Infinity;}
  update(hero,objects,now){
   const present=new Set();
   for(const object of objects){
    present.add(object.id);const recipe=recipes[object.kind],previous=this.previous.get(object.id)||object;
    const contact=hits(this.previousHero||hero,hero,previous,object,(hero.radius||0)+(object.radius||0));
    if(recipe&&contact&&!this.used.has(object.id)&&now-this.last>=this.cooldown){
     this.used.add(object.id);this.last=now;
     this.emit({type:'scene.interaction',objectId:object.id,kind:object.kind,action:recipe.action,label:recipe.label,at:now,position:{x:object.x,y:object.y}});
    }
    this.previous.set(object.id,{x:object.x,y:object.y});
   }
   for(const id of this.previous.keys())if(!present.has(id))this.previous.delete(id);
   this.previousHero={x:hero.x,y:hero.y};
  }
 }
 globalThis.SceneInteractionCore={SceneInteractions,recipes,hits};
})();
