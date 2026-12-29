using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Cocos2D;

namespace tests;

public class Bug458Layer : BugsTestBaseLayer
{
    public override bool Init()
    {
        if (base.Init())
        {
            // ask director the the window size
            CCSize size = CCDirector.SharedDirector.WinSize;

            QuestionContainerSprite question = new QuestionContainerSprite();
            QuestionContainerSprite question2 = new QuestionContainerSprite();

            //		[question setContentSize:CGSizeMake(50,50)];
            //		[question2 setContentSize:CGSizeMake(50,50)];

            // The third node is the disabled image, not the callback's target as in cocos2d-x.
            // Pass none explicitly: the constructors without one reuse the normal image, which
            // adds it to the item twice and hides it.
            CCMenuItemSprite sprite = new CCMenuItemSprite(question2, question, null, selectAnswer);
            CCLayerColor layer = new CCLayerColor(new CCColor4B(0, 0, 255, 255), 100, 100);


            CCLayerColor layer2 = new CCLayerColor(new CCColor4B(255, 0, 0, 255), 100, 100);
            CCMenuItemSprite sprite2 = new CCMenuItemSprite(layer, layer2, null, selectAnswer);
            CCMenu menu = new CCMenu(sprite, sprite2);
            menu.AlignItemsVertically(100);
            menu.Position = new CCPoint(size.Width / 2, size.Height / 2);

            // add the label as a child to this Layer
            AddChild(menu);

            return true;
        }
        return false;
    }

    public void selectAnswer(object sender)
    {
        CCLog.Log("Selected");
    }
}
